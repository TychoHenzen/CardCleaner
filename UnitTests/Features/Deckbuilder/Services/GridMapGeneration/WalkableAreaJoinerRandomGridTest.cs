using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// <see cref="WalkableAreaJoiner"/> on random grids: whatever the share of walkable cells, it opens only blocked
/// cells, each once, and they leave one area.
/// </summary>
[TestSuite]
public class WalkableAreaJoinerRandomGridTest
{
    [TestCase]
    public static void TheSameGridAlwaysGivesTheSameCellsInTheSameOrder()
    {
        var walkable = WalkableGrids.Random(new System.Random(11), new Vector2I(14, 9), 0.45);

        var first = WalkableAreaJoiner.FindCellsToOpen(walkable);
        var second = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(first.SequenceEqual(second)).IsTrue();
    }

    [TestCase]
    public static void GridsOfEveryDensityComeOutAsOneAreaByOpeningOnlyBlockedCells()
    {
        // The grids are drawn one after another from one stream, then joined and checked side by side.
        var random = new System.Random(2026);
        var grids = Enumerable.Range(0, 300).Select(_ =>
        {
            var size = new Vector2I(3 + random.Next(20), 3 + random.Next(20));
            return WalkableGrids.Random(random, size, random.NextDouble());
        }).ToArray();

        var broken = grids.AsParallel().Count(walkable => !IsJoinedByOpeningBlockedCellsOnce(walkable));

        AssertThat(broken).IsEqual(0);
    }

    private static bool IsJoinedByOpeningBlockedCellsOnce(bool[,] walkable)
    {
        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);
        return opened.All(cell => !walkable[cell.Y, cell.X])
            && opened.Distinct().Count() == opened.Count
            && WalkableGrids.IsOneArea(WalkableGrids.WalkableCells(walkable).Concat(opened));
    }
}
