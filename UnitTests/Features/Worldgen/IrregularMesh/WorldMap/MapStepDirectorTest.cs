using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// The map step director: how each move of the session shows, in the requests it raises for the screen's nodes.
/// The test stands in for the movement animation: it answers a move request by marking the step under way.
/// </summary>
[TestSuite]
public class MapStepDirectorTest
{
    private readonly List<string> _log = new();

    private IrregularMeshNs.IrregularMeshMapData _mapData = null!;
    private IrregularMeshNs.IPlayerCursor _cursor = null!;
    private IMapStepDirector _director = null!;
    private bool _owns;

    [BeforeTest]
    public void Setup()
    {
        _log.Clear();
        _owns = true;
        _mapData = new IrregularMeshNs.IrregularMeshMapData(IrregularTestMeshes.TwoByTwo());
        _cursor = IrregularMeshNs.PlayerCursors.Create(_mapData, 0);
        _director = MapStepDirectors.Create(() => _owns);
        _director.MoveRequested += cell =>
        {
            _log.Add($"move {cell}");
            _cursor.TryBeginMove(cell);
        };
        _director.TeleportRequested += cell =>
        {
            _log.Add($"teleport {cell}");
            _cursor.Teleport(cell);
        };
        _director.PlayerPlaced += pos => _log.Add($"place {pos}");
        _director.FogUpdateRequested += (seen, visible) => _log.Add($"fog {seen.Count}/{visible.Count}");
        _director.EnemyRemoveRequested += cell => _log.Add($"enemy {cell}");
        _director.StepShown += (cell, _) => _log.Add($"shown {cell}");
        _director.StepReported += () => _log.Add("reported");
        _director.Open(_mapData, _cursor, true);
    }

    private Vector2 Center(int cell) => _mapData.GetCellCenter(cell);

    private static HashSet<int> Cells(params int[] cellIds) => new(cellIds);

    [TestCase]
    public void AMoveToANeighbourAnimatesAndIsShownWhenThePlayerArrives()
    {
        _director.PlayerMoved(Center(1));

        AssertThat(_log).ContainsExactly("move 1");

        _cursor.CompleteMove(1);
        _director.MovementCompleted(1);

        AssertThat(_log).ContainsExactly("move 1", $"place {Center(1)}", "shown 1", "reported");
    }

    [TestCase]
    public void AMoveToACellThatIsNotNextToThePlayerShowsAtOnce()
    {
        _director.PlayerMoved(Center(3));

        AssertThat(_log).ContainsExactly("teleport 3", $"place {Center(3)}", "shown 3", "reported");
    }

    [TestCase]
    public void AMoveThatArrivesWhileOneAnimatesFirstEndsThatAnimation()
    {
        _director.PlayerMoved(Center(1));

        // Cell 2 only touches cell 1 at a corner, so after the first animation ends the player jumps there
        _director.PlayerMoved(Center(2));

        AssertThat(_log).ContainsExactly(
            "move 1",
            "teleport 1", $"place {Center(1)}", "shown 1", "reported",
            "teleport 2", $"place {Center(2)}", "shown 2", "reported");
    }

    [TestCase]
    public void AMovementCompletionForAnotherCellIsIgnored()
    {
        _director.PlayerMoved(Center(1));

        _director.MovementCompleted(2);

        AssertThat(_log).ContainsExactly("move 1");
    }

    [TestCase]
    public void APositionOutsideTheMapIsReportedShownWithNoMove()
    {
        _director.PlayerMoved(new Vector2(500, 500));

        AssertThat(_log).ContainsExactly("reported");
    }

    [TestCase]
    public void WithNoCursorAMoveIsOnlyReported()
    {
        _director.Open(_mapData, null, true);

        _director.PlayerMoved(Center(1));

        AssertThat(_log).ContainsExactly("reported");
    }

    [TestCase]
    public void VisibilityIsShownAtOnceWhenNothingAnimates()
    {
        _director.VisibilityUpdated(Cells(0, 1), Cells(0));

        AssertThat(_log).ContainsExactly("fog 2/1");
    }

    [TestCase]
    public void VisibilityWaitsForThePlayerToArriveAndComesBeforeTheStepIsShown()
    {
        _director.PlayerMoved(Center(1));

        _director.VisibilityUpdated(Cells(0, 1), Cells(1));

        AssertThat(_log).ContainsExactly("move 1");

        _director.MovementCompleted(1);

        AssertThat(_log).ContainsExactly("move 1", $"place {Center(1)}", "fog 2/1", "shown 1", "reported");
    }

    [TestCase]
    public void OnlyTheLastVisibilityWaitingIsShown()
    {
        _director.PlayerMoved(Center(1));
        _director.VisibilityUpdated(Cells(0), Cells(0));
        _director.VisibilityUpdated(Cells(0, 1, 2), Cells(1));

        _director.MovementCompleted(1);

        AssertThat(_log).Contains("fog 3/1");
        AssertBool(_log.Contains("fog 1/1")).IsFalse();
    }

    [TestCase]
    public void VisibilityStaysWaitingWhileTheScreenDoesNotOwnTheSession()
    {
        _owns = false;
        _director.VisibilityUpdated(Cells(0), Cells(0));

        AssertThat(_log).IsEmpty();

        _owns = true;
        _director.PlayerMoved(Center(3));

        AssertThat(_log).Contains("fog 1/1");
    }

    [TestCase]
    public void ReleasingTheSessionDropsVisibilityStillWaiting()
    {
        _director.PlayerMoved(Center(1));
        _director.VisibilityUpdated(Cells(0), Cells(0));

        _director.ReleaseSession();
        _director.MovementCompleted(1);

        AssertThat(_log).ContainsExactly("move 1", $"place {Center(1)}", "shown 1", "reported");
    }

    [TestCase]
    public void VisibilityOfAViewWithNoFogIsIgnored()
    {
        _director.Open(_mapData, _cursor, false);

        _director.VisibilityUpdated(Cells(0), Cells(0));

        AssertThat(_log).IsEmpty();
    }

    [TestCase]
    public void ADefeatedEnemyIsRemovedAndThePlayerTakesItsCell()
    {
        _director.EnemyDefeated(2);

        AssertThat(_log).ContainsExactly("enemy 2", "teleport 2", $"place {Center(2)}");
    }

    [TestCase]
    public void ADefeatedEnemyDuringAStepIsRemovedWithoutMovingThePlayer()
    {
        _director.PlayerMoved(Center(1));

        _director.EnemyDefeated(2);

        AssertThat(_log).ContainsExactly("move 1", "enemy 2");
    }

    [TestCase]
    public void ADirectorThatIsNotOpenIgnoresADefeatedEnemy()
    {
        _director.Close();

        _director.EnemyDefeated(2);

        AssertThat(_log).IsEmpty();
    }

    [TestCase]
    public void ClosingDropsTheStepUnderWay()
    {
        _director.PlayerMoved(Center(1));
        _director.Close();

        _director.MovementCompleted(1);

        AssertThat(_log).ContainsExactly("move 1");
    }

    [TestCase]
    public void TheMovementAnimationsPositionMovesThePlayerSprite()
    {
        _director.PositionUpdated(new Vector2(3, 4));

        AssertThat(_log).ContainsExactly($"place {new Vector2(3, 4)}");
    }
}
