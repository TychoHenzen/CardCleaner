using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;
using CardCleaner.Tests.TestUtilities.Fixtures;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// A whole session through the director, with the harness running the deferred calls and the game timer: its
/// exploration reports cell ids and world positions, a won fight awards loot, and a lost one ends the session.
/// </summary>
[TestSuite]
public class SessionDirectorFlowTest
{
    // Every element at 1.0 deals 80 damage a hit, more than any enemy of the fixture's map has health.
    private static readonly CardSignature StrongAbility = new(new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f });

    private static readonly CardSignature SeedCard = new(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f });

    [TestCase]
    public void ExplorationReportsCellIdsAndWorldPositions()
    {
        var run = RunSessionToEnd(StrongAbility);
        var events = run.Events;
        var loot = run.Loot;

        AssertInt(events.Moves.Count).OverrideFailureMessage("The session never moved the player").IsGreater(0);
        AssertBool(events.Moves.All(position => events.Map!.GetCellAtPosition(position).HasValue))
            .OverrideFailureMessage("A move reported a world position outside the map")
            .IsTrue();
        AssertInt(events.VisitedCells.Count)
            .OverrideFailureMessage("VisitedCellsUpdated never reported a cell")
            .IsGreater(0);
        AssertBool(events.VisitedCells.All(events.Map!.IsValidCell))
            .OverrideFailureMessage("VisitedCellsUpdated reported a cell outside the map")
            .IsTrue();
        AssertInt(events.VisibilityUpdates).OverrideFailureMessage("VisibilityCellsUpdated never fired").IsGreater(0);
        AssertInt(events.PathUpdates).OverrideFailureMessage("PathCellsUpdated never fired").IsGreater(0);
        var invalid = string.Join(", ", events.InvalidCells);
        AssertInt(events.InvalidCells.Count)
            .OverrideFailureMessage($"Visibility or path events reported cells outside the map: [{invalid}]")
            .IsEqual(0);

        // The fixture's map holds one enemy, and the strong ability kills it with its first hit.
        var defeated = string.Join(", ", events.DefeatedCells);
        AssertBool(events.DefeatedCells.SequenceEqual(new[] { events.EnemyCell }))
            .OverrideFailureMessage($"Defeated cells [{defeated}], expected [{events.EnemyCell}]")
            .IsTrue();
        AssertInt(loot.Count).OverrideFailureMessage("The won fight generated no loot").IsGreater(0);
    }

    [TestCase]
    public void ALostFightReportsNoDefeatedCellAndNoLoot()
    {
        // An all-zero ability deals 1 damage a turn, so the map's enemy always wins.
        var run = RunSessionToEnd(new CardSignature());
        var events = run.Events;
        var loot = run.Loot;

        var defeated = string.Join(", ", events.DefeatedCells);
        AssertInt(events.DefeatedCells.Count)
            .OverrideFailureMessage($"A lost fight reported defeated cells [{defeated}]")
            .IsEqual(0);
        AssertInt(loot.Count).OverrideFailureMessage("A lost fight generated loot").IsEqual(0);
    }

    [TestCase]
    public void AFinishedSessionWaitsForTheNextOneAndStopsTheTimer()
    {
        var harness = new SessionHarness();
        var history = new List<SessionState>();
        harness.Director.StateChanged += history.Add;

        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { StrongAbility },
            new SmallMapGenerator(), null);
        harness.StepUntil(() => history.Contains(SessionState.SessionComplete) && history[^1] ==
            SessionState.WaitingForCards);

        AssertThat(history.ToArray()).IsEqual(new[]
        {
            SessionState.GeneratingMap, SessionState.Exploring, SessionState.InCombat, SessionState.GeneratingLoot,
            SessionState.SessionComplete, SessionState.WaitingForCards
        });
        AssertBool(harness.TimerRunning).IsFalse();
        AssertThat(harness.Director.CurrentGeneratedMap).IsNull();
    }

    [TestCase]
    public void ExplorationStepsRunOnTheShortDelayAndCombatTurnsOnTheLongOne()
    {
        var harness = new SessionHarness();
        var waits = new List<float>();
        harness.Director.TimerWaitChanged += waits.Add;

        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { StrongAbility },
            new SmallMapGenerator(), null);
        harness.StepUntil(() => harness.Director.CurrentState == SessionState.SessionComplete);

        AssertThat(waits.First()).IsEqual(0.1f);
        AssertThat(waits.Contains(1.0f)).IsTrue();
    }

    private static SessionRun RunSessionToEnd(CardSignature ability)
    {
        var harness = new SessionHarness();
        var events = new SessionEvents(harness.Director);
        var loot = new List<CardSignature>();
        harness.Director.LootGenerated += generated => loot = generated;

        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { ability },
            new SmallMapGenerator(), null);
        harness.StepUntil(() => events.Completed);

        AssertBool(events.Completed).OverrideFailureMessage("The session never completed").IsTrue();
        AssertBool(events.Fought).OverrideFailureMessage("The session ended without a fight").IsTrue();
        return new SessionRun(events, loot);
    }

    /// <summary>The events of a finished session and the loot it awarded.</summary>
    private sealed record SessionRun(SessionEvents Events, List<CardSignature> Loot);

    /// <summary>What a session reported through its cell-id and world-position events.</summary>
    private sealed class SessionEvents
    {
        public SessionEvents(ISessionDirector director)
        {
            director.GeneratedMapReady += generated =>
            {
                var grid = (IGridGeneratedMap)generated;
                Map = generated.GetMapData();
                EnemyCell = grid.GridMapData.PositionToCellId(grid.RawMapData.EnemyPositions[0]);
            };
            director.PlayerMovedWorld += Moves.Add;
            director.VisitedCellsUpdated += cells => VisitedCells.UnionWith(cells);
            director.VisibilityCellsUpdated += (seen, visible) =>
            {
                VisibilityUpdates++;
                InvalidCells.AddRange(seen.Concat(visible).Where(cell => !Map!.IsValidCell(cell)));
            };
            director.PathCellsUpdated += (path, target) =>
            {
                PathUpdates++;
                InvalidCells.AddRange(path.Where(cell => !Map!.IsValidCell(cell)));
                if (target is { } targetCell && !Map!.IsValidCell(targetCell))
                    InvalidCells.Add(targetCell);
            };
            director.EnemyDefeatedCell += DefeatedCells.Add;
            director.StateChanged += state =>
            {
                Fought |= state == SessionState.InCombat;
                Completed |= state == SessionState.SessionComplete;
            };
        }

        public IMapData? Map { get; private set; }
        public int EnemyCell { get; private set; } = -1;
        public List<Vector2> Moves { get; } = new();
        public HashSet<int> VisitedCells { get; } = new();
        public int VisibilityUpdates { get; private set; }
        public int PathUpdates { get; private set; }
        public List<int> DefeatedCells { get; } = new();
        public List<int> InvalidCells { get; } = new();
        public bool Fought { get; private set; }
        public bool Completed { get; private set; }
    }
}
