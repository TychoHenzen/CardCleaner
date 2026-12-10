using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

/// <summary>
/// The WFC solver's cell selection: the open cell with the lowest weighted entropy among those next to a collapsed
/// cell, with ties broken at random.
/// </summary>
[TestSuite]
public class EntropyCacheTest
{
    private static readonly Dictionary<string, float> EvenWeights = new()
    {
        ["grass"] = 1.0f,
        ["dirt"] = 1.0f,
        ["sand"] = 1.0f
    };

    private static readonly Dictionary<string, float> DominantWeights = new()
    {
        ["grass"] = 10.0f,
        ["dirt"] = 0.1f,
        ["sand"] = 0.1f
    };

    [TestCase]
    public void PicksTheCellWithOneDominantTileOverACellWithEvenWeights()
    {
        var grid = new WfcGrid(2, 2, new[] { "grass", "dirt", "sand" });
        grid.GetCell(0, 1).CollapseTo("grass");
        grid.GetCell(1, 0).CollapseTo("dirt");

        var selected = Select(grid, pos => pos == new Vector2I(0, 0) ? DominantWeights : EvenWeights, 42);

        AssertThat(selected).IsEqual(new Vector2I(0, 0));
    }

    [TestCase]
    public void ReturnsNoCellWhenEveryCellIsCollapsed()
    {
        var grid = new WfcGrid(2, 2, new[] { "grass", "dirt" });
        grid.GetCell(0, 0).CollapseTo("grass");
        grid.GetCell(0, 1).CollapseTo("dirt");
        grid.GetCell(1, 0).CollapseTo("grass");
        grid.GetCell(1, 1).CollapseTo("dirt");

        var selected = Select(grid, _ => EvenWeights, 42);

        AssertThat(selected).IsNull();
    }

    [TestCase]
    public void SkipsALowerEntropyCellThatHasNoCollapsedNeighbor()
    {
        // A row of five cells with the left end collapsed: only (1,0) touches it. The far end (4,0) has the lowest
        // entropy, but the solver grows the map from its collapsed cells, so it must not be picked yet.
        var grid = new WfcGrid(5, 1, new[] { "grass", "dirt", "sand" });
        grid.GetCell(0, 0).CollapseTo("grass");

        var selected = Select(grid, pos => pos == new Vector2I(4, 0) ? DominantWeights : EvenWeights, 42);

        AssertThat(selected).IsEqual(new Vector2I(1, 0));
    }

    [TestCase]
    public void PicksAtRandomAmongTheCellsTiedForTheLowestEntropy()
    {
        // The collapsed center of a 3x3 grid leaves four edge cells next to it, all with the same entropy.
        var tied = new HashSet<Vector2I>
        {
            new(1, 0), new(0, 1), new(2, 1), new(1, 2)
        };
        var picked = new HashSet<Vector2I>();

        for (ulong seed = 0; seed < 40; seed++)
        {
            var grid = new WfcGrid(3, 3, new[] { "grass", "dirt", "sand" });
            grid.GetCell(1, 1).CollapseTo("grass");

            var selected = Select(grid, _ => EvenWeights, seed);

            AssertThat(selected).IsNotNull();
            picked.Add(selected!.Value);
        }

        AssertThat(picked.SetEquals(tied)).IsTrue();
    }

    private static Vector2I? Select(
        WfcGrid grid,
        Func<Vector2I, IReadOnlyDictionary<string, float>> weightsAt,
        ulong seed)
    {
        var cellId = new EntropyCache().GetLowestEntropyCellId(
            grid,
            id => grid.GetCell(id).GetWeightedEntropy(weightsAt(grid.CellIdToPosition(id))),
            RandomSources.Create(seed));
        return cellId == null ? null : grid.CellIdToPosition(cellId.Value);
    }
}
