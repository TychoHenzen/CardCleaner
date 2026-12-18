using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Fixtures;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services;

/// <summary>
/// The wiring of the GameSessionService node to its session director: injection builds the director, the node runs
/// the game timer and the deferred calls the director asks for, forwards its events, and hosts a progress node for
/// each generation. The session's decisions are covered by the SessionDirector suites of the unit tier.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GameSessionServiceSceneTest
{
    // Every element at 1.0 deals 80 damage a hit, more than any enemy of the fixture's map has health.
    private static readonly CardSignature StrongAbility = new(new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f });

    private static readonly CardSignature SeedCard = new(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f });

    [TestCase]
    public void BeforeInjectionTheServiceIsWaitingAndStartsNothing()
    {
        var service = new GameSessionService();
        try
        {
            AssertThat(service.CurrentState).IsEqual(SessionState.WaitingForCards);
            AssertThat(service.CurrentMapData).IsNull();

            var seeds = new List<CardSignature> { new() };
            service.StartSession(seeds, seeds, new SmallMapGenerator());

            AssertThat(service.CurrentState).IsEqual(SessionState.WaitingForCards);
        }
        finally
        {
            service.Free();
        }
    }

    [TestCase]
    public void InjectingAgainKeepsTheLiveSession()
    {
        var service = new GameSessionService();
        try
        {
            TestServices.Inject(service);
            var events = 0;
            service.StateChanged += _ => events++;

            TestServices.Inject(service);

            AssertThat(service.CurrentState).IsEqual(SessionState.WaitingForCards);
            AssertThat(events).IsEqual(0);
        }
        finally
        {
            service.Free();
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheNodeRunsTheTimerAndTheDeferredCallsOfASessionToItsEnd()
    {
        var service = TestServices.CreateGameSession();
        Assertions.AddNode(service);
        await ISceneRunner.SyncProcessFrame;
        service.PlayerMovedWorld += _ => service.ReportStepShown();
        var states = new List<SessionState>();
        var loot = new List<CardSignature>();
        service.StateChanged += states.Add;
        service.LootGenerated += generated => loot = generated;

        using (FastClock.Start())
        {
            service.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { StrongAbility },
                new SmallMapGenerator());
            await BoundedWait.ProcessFramesUntil(() => states.Contains(SessionState.SessionComplete), 3000);
        }

        AssertThat(states).Contains(SessionState.Exploring, SessionState.InCombat, SessionState.SessionComplete);
        AssertInt(loot.Count).OverrideFailureMessage("The won fight generated no loot").IsGreater(0);
        await BoundedWait.ProcessFramesUntil(() => service.CurrentState == SessionState.WaitingForCards, 300);
        AssertThat(service.CurrentState).IsEqual(SessionState.WaitingForCards);
    }

    [TestCase(Timeout = 20000)]
    public async Task EachGenerationHostsAProgressNodeThatIsFreedWhenItEndsOrIsCancelled()
    {
        var service = TestServices.CreateGameSession();
        Assertions.AddNode(service);
        await ISceneRunner.SyncProcessFrame;
        var generator = new CancellationBlockingMapGenerator();

        service.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, generator);
        await ISceneRunner.SyncProcessFrame;
        await generator.Started.Task;
        AssertThat(CountProgressNodes(service)).IsEqual(1);
        var stale = service.CurrentGenerationTask;
        AssertThat(stale).IsNotNull();

        service.ResetSession();
        await stale!;
        await BoundedWait.ProcessFramesUntil(() => CountProgressNodes(service) == 0, 60);
        await BoundedWait.ForQueuedFrees();
        AssertThat(service.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(CountProgressNodes(service)).IsEqual(0);

        service.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() },
            new SmallMapGenerator());
        await ISceneRunner.SyncProcessFrame;
        await service.CurrentGenerationTask!;
        await BoundedWait.ProcessFramesUntil(() => service.CurrentState == SessionState.Exploring, 300);
        await BoundedWait.ProcessFramesUntil(() => CountProgressNodes(service) == 0, 60);
        await BoundedWait.ForQueuedFrees();

        AssertThat(service.CurrentState).IsEqual(SessionState.Exploring);
        AssertThat(service.CurrentGeneratedMap).IsNotNull();
        AssertThat(CountProgressNodes(service)).IsEqual(0);
    }

    private static int CountProgressNodes(Node service)
    {
        var count = 0;
        foreach (var child in service.GetChildren())
        {
            if (child is GodotProgress)
                count++;
        }

        return count;
    }

    private sealed class CancellationBlockingMapGenerator : IMapGenerator
    {
        public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IGeneratedMap> GenerateAsync(
            MapGenerationConfig config,
            IProgress<float>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Started.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return null!;
        }
    }
}
