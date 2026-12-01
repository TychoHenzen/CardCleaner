using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;
using CardCleaner.Scripts.Core.Randomness;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc.Constraints;

[TestSuite]
public class WfcConstraintContextTest
{
    private WfcGrid _grid = null!;
    private WfcNeighborListTopology _star = null!;

    [BeforeTest]
    public void Setup()
    {
        _grid = new WfcGrid(5, 5, new[] { "grass", "dirt" });
        _star = new WfcNeighborListTopology(
            new[] { new[] { 1, 2, 3 }, new[] { 0 }, new[] { 0 }, new[] { 0 } }, new[] { "grass", "dirt" });
    }

    [TestCase]
    public void WfcConstraintContext_InitializesCorrectly()
    {
        // Context struct should hold all required properties
        var rng = RandomSources.Create(42);

        var context = new WfcConstraintContext
        {
            CellId = _grid.PositionToCellId(new Vector2I(2, 3)),
            TileId = "grass",
            Topology = _grid,
            Rng = rng
        };

        AssertThat(context.Position).IsEqual(new Vector2I(2, 3));
        AssertThat(context.TileId).IsEqual("grass");
        AssertThat(context.Grid).IsNotNull();
        AssertThat(context.Grid).IsSame(_grid);
        AssertThat(context.Rng).IsNotNull();
        AssertThat(context.Rng).IsSame(rng);
    }

    [TestCase]
    public void WfcConstraintContext_DefaultRngIsNull()
    {
        // Optional RNG property defaults correctly to null
        var context = new WfcConstraintContext
        {
            CellId = _grid.PositionToCellId(new Vector2I(1, 1)),
            TileId = "grass",
            Topology = _grid
            // Rng not specified
        };

        AssertThat(context.Rng).IsNull();
    }

    [TestCase]
    public void CountSameTypeNeighbors_OnAGrid_CountsAdjacentCellsCollapsedToTheTile()
    {
        _grid.GetCell(_grid.PositionToCellId(new Vector2I(2, 1))).CollapseTo("grass");
        _grid.GetCell(_grid.PositionToCellId(new Vector2I(1, 2))).CollapseTo("grass");
        _grid.GetCell(_grid.PositionToCellId(new Vector2I(3, 2))).CollapseTo("dirt");
        _grid.GetCell(_grid.PositionToCellId(new Vector2I(3, 3))).CollapseTo("grass"); // diagonal, so not adjacent

        var cellId = _grid.PositionToCellId(new Vector2I(2, 2));
        var context = new WfcConstraintContext { CellId = cellId, TileId = "grass", Topology = _grid };

        AssertInt(context.CountSameTypeNeighbors()).IsEqual(2);
    }

    [TestCase]
    public void CountSameTypeNeighbors_OnANeighborList_CountsListedCellsCollapsedToTheTile()
    {
        _star.GetCell(1).CollapseTo("grass");
        _star.GetCell(2).CollapseTo("dirt");
        _star.GetCell(3).CollapseTo("grass");

        var context = new WfcConstraintContext { CellId = 0, TileId = "grass", Topology = _star };

        AssertInt(context.CountSameTypeNeighbors()).IsEqual(2);
    }

    [TestCase]
    public void CountSameTypeNeighbors_WithNeighborInfo_ReturnsThePrecomputedCount()
    {
        var none = new Dictionary<int, string>();
        var context = new WfcConstraintContext
        {
            CellId = _grid.PositionToCellId(new Vector2I(2, 2)), TileId = "grass", Topology = _grid,
            NeighborInfo = new CollapsedNeighborInfo { Neighbors = none, WindowNeighbors = none, SameTypeCount = 3 }
        };

        AssertInt(context.CountSameTypeNeighbors()).IsEqual(3);
    }
}
