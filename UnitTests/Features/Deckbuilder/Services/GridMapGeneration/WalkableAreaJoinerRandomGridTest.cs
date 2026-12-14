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
        var random = new System.Random(2026);
        for (var round = 0; round < 300; round++)
        {
            var size = new Vector2I(3 + random.Next(20), 3 + random.Next(20));
            var walkable = WalkableGrids.Random(random, size, random.NextDouble());

            var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

            AssertThat(opened.All(cell => !walkable[cell.Y, cell.X])).IsTrue();
            AssertThat(opened.Distinct().Count()).IsEqual(opened.Count);
            AssertThat(WalkableGrids.IsOneArea(WalkableGrids.WalkableCells(walkable).Concat(opened))).IsTrue();
        }
    }
}
