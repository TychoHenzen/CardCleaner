using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// Which blocked cells <see cref="WalkableAreaJoiner"/> opens so that all walkable ground is one area. A grid is
/// written as rows of text: '.' is walkable, '#' is blocked.
/// </summary>
[TestSuite]
public class WalkableAreaJoinerTest
{
    [TestCase]
    public static void GroundThatIsAlreadyOneAreaOpensNothing()
    {
        var walkable = Grid("..#..", ".....", "#.#.#");

        AssertThat(WalkableAreaJoiner.FindCellsToOpen(walkable)).IsEmpty();
    }

    [TestCase]
    public static void AGridWithNoWalkableCellOpensNothing()
    {
        AssertThat(WalkableAreaJoiner.FindCellsToOpen(Grid("###", "###"))).IsEmpty();
    }

    [TestCase]
    public static void TwoAreasApartByOneWallCellOpenThatCell()
    {
        var walkable = Grid("..#..", "..#..");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0].X).IsEqual(2);
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void AreasApartByAThickWallAndAThinSpotOpenOnlyTheThinSpot()
    {
        // The wall between the two blocks is two cells thick in rows 0 and 2, and one cell thick in row 1.
        var walkable = Grid(
            "..##..",
            "...#..",
            "..##..");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0]).IsEqual(new Vector2I(3, 1));
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void AWallColumnBetweenTwoAreasOpensOneCellOfTheColumn()
    {
        var walkable = Grid("...#.", "...#.", "...#.");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0].X).IsEqual(3);
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void AreasThatTouchOnlyAtACornerAreTwoAreas()
    {
        var walkable = Grid(".#", "#.");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void AChainOfAreasIsJoinedWithOneCellBetweenEachPair()
    {
        var walkable = Grid(".#.#.#.");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(3);
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void AnOpenedPathThatAlreadyTouchesAnotherAreaJoinsThatAreaWithoutOpeningMore()
    {
        // Opening the one wall cell between the left block and the right pair also touches the lone cell above it.
        var walkable = Grid(
            "##.##",
            "..#..",
            "...##");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0]).IsEqual(new Vector2I(2, 1));
        AssertThat(IsOneArea(walkable, opened)).IsTrue();
    }

    [TestCase]
    public static void TheSameGridAlwaysGivesTheSameCellsInTheSameOrder()
    {
        var walkable = RandomGrid(new System.Random(11), 14, 9, 0.45);

        var first = WalkableAreaJoiner.FindCellsToOpen(walkable);
        var second = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(first.SequenceEqual(second)).IsTrue();
    }

    [TestCase]
    public static void RandomGridsOfEveryDensityComeOutAsOneAreaByOpeningOnlyBlockedCells()
    {
        var random = new System.Random(2026);
        for (var round = 0; round < 300; round++)
        {
            var walkable = RandomGrid(random, 3 + random.Next(20), 3 + random.Next(20), random.NextDouble());

            var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

            AssertThat(opened.All(cell => !walkable[cell.Y, cell.X])).IsTrue();
            AssertThat(opened.Distinct().Count()).IsEqual(opened.Count);
            AssertThat(IsOneArea(walkable, opened)).IsTrue();
        }
    }

    private static bool[,] Grid(params string[] rows)
    {
        var walkable = new bool[rows.Length, rows[0].Length];
        for (var y = 0; y < rows.Length; y++)
        for (var x = 0; x < rows[y].Length; x++)
            walkable[y, x] = rows[y][x] == '.';
        return walkable;
    }

    private static bool[,] RandomGrid(System.Random random, int width, int height, double walkableShare)
    {
        var walkable = new bool[height, width];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            walkable[y, x] = random.NextDouble() < walkableShare;
        return walkable;
    }

    /// <summary>Whether the walkable cells, together with the opened ones, are one 4-connected area.</summary>
    private static bool IsOneArea(bool[,] walkable, IEnumerable<Vector2I> opened)
    {
        var cells = new HashSet<Vector2I>(opened);
        for (var y = 0; y < walkable.GetLength(0); y++)
        for (var x = 0; x < walkable.GetLength(1); x++)
        {
            if (walkable[y, x])
                cells.Add(new Vector2I(x, y));
        }

        if (cells.Count == 0)
            return true;

        var seen = new HashSet<Vector2I> { cells.First() };
        var pending = new Stack<Vector2I>(seen);
        Vector2I[] steps = { Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up };
        while (pending.Count > 0)
        {
            var cell = pending.Pop();
            foreach (var step in steps)
            {
                if (cells.Contains(cell + step) && seen.Add(cell + step))
                    pending.Push(cell + step);
            }
        }

        return seen.Count == cells.Count;
    }
}
