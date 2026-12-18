using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// The player cursor: which steps between cells are allowed, and what a step or a teleport leaves behind.
/// </summary>
[TestSuite]
public class PlayerCursorTest
{
    private IrregularMeshNs.IrregularMesh _mesh = null!;
    private IrregularMeshNs.IrregularMeshMapData _mapData = null!;
    private IrregularMeshNs.IPlayerCursor _cursor = null!;

    [BeforeTest]
    public void Setup()
    {
        _mesh = IrregularTestMeshes.TwoByTwo();
        _mapData = new IrregularMeshNs.IrregularMeshMapData(_mesh);
        _cursor = IrregularMeshNs.PlayerCursors.Create(_mapData, 0);
    }

    [TestCase]
    public void TheCursorStartsInTheStartCellAndStandstill()
    {
        AssertThat(_cursor.CurrentCellId).IsEqual(0);
        AssertBool(_cursor.IsMoving).IsFalse();
        AssertThat(_cursor.CellCenter(2)).IsEqual(_mapData.GetCellCenter(2));
        AssertThat(_cursor.CellAt(_mapData.GetCellCenter(1))).IsEqual(1);
    }

    [TestCase]
    public void AStepToAnAdjacentPassableCellBegins()
    {
        AssertBool(_cursor.CanMoveTo(1)).IsTrue();
        AssertBool(_cursor.TryBeginMove(1)).IsTrue();
        AssertBool(_cursor.IsMoving).IsTrue();
        AssertThat(_cursor.CurrentCellId).IsEqual(0);
    }

    [TestCase]
    public void ACellOffTheMapCannotBeSteppedTo()
    {
        AssertBool(_cursor.TryBeginMove(-1)).IsFalse();
        AssertBool(_cursor.TryBeginMove(99)).IsFalse();
        AssertBool(_cursor.IsMoving).IsFalse();
    }

    [TestCase]
    public void ACellThatOnlyTouchesAtACornerIsNotAdjacent()
    {
        AssertBool(_cursor.TryBeginMove(3)).IsFalse();
        AssertBool(_cursor.IsMoving).IsFalse();
    }

    [TestCase]
    public void AnImpassableCellCannotBeSteppedTo()
    {
        foreach (var vertexId in _mesh.Quads[1].VertexIds)
            _mesh.Vertices[vertexId].TerrainType = 0;

        AssertBool(_cursor.TryBeginMove(1)).IsFalse();
    }

    [TestCase]
    public void NoSecondStepBeginsWhileOneIsUnderWay()
    {
        _cursor.TryBeginMove(1);

        AssertBool(_cursor.CanMoveTo(2)).IsFalse();
        AssertBool(_cursor.TryBeginMove(2)).IsFalse();
    }

    [TestCase]
    public void CompletingAStepPutsThePlayerInTheNewCellAndEndsTheStep()
    {
        _cursor.TryBeginMove(1);

        _cursor.CompleteMove(1);

        AssertThat(_cursor.CurrentCellId).IsEqual(1);
        AssertBool(_cursor.IsMoving).IsFalse();
    }

    [TestCase]
    public void CancellingAStepKeepsThePlayerWhereItWas()
    {
        _cursor.TryBeginMove(1);

        _cursor.CancelMove();

        AssertThat(_cursor.CurrentCellId).IsEqual(0);
        AssertBool(_cursor.IsMoving).IsFalse();
    }

    [TestCase]
    public void ATeleportReportsWhetherANewCellWasEnteredAndEndsTheStep()
    {
        _cursor.TryBeginMove(1);

        AssertThat(_cursor.Teleport(2)).IsEqual(true);
        AssertThat(_cursor.CurrentCellId).IsEqual(2);
        AssertBool(_cursor.IsMoving).IsFalse();
        AssertThat(_cursor.Teleport(2)).IsEqual(false);
    }

    [TestCase]
    public void ATeleportToACellOffTheMapChangesNothing()
    {
        _cursor.TryBeginMove(1);

        AssertThat(_cursor.Teleport(-1)).IsNull();
        AssertThat(_cursor.CurrentCellId).IsEqual(0);
        AssertBool(_cursor.IsMoving).IsTrue();
    }
}
