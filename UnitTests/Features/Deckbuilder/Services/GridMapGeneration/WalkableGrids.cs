using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>Grids of walkable cells for the join tests, and the check that a set of cells is one area.</summary>
internal static class WalkableGrids
{
    private static readonly Vector2I[] Steps = { Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up };

    /// <summary>A grid written as rows of text: '.' is walkable and anything else is blocked.</summary>
    public static bool[,] FromRows(params string[] rows)
    {
        var walkable = new bool[rows.Length, rows[0].Length];
        for (var y = 0; y < rows.Length; y++)
        for (var x = 0; x < rows[y].Length; x++)
            walkable[y, x] = rows[y][x] == '.';
        return walkable;
    }

    /// <summary>A grid in which each cell is walkable with the given chance.</summary>
    public static bool[,] Random(System.Random random, Vector2I size, double walkableShare)
    {
        var walkable = new bool[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            walkable[y, x] = random.NextDouble() < walkableShare;
        return walkable;
    }

    public static IEnumerable<Vector2I> WalkableCells(bool[,] walkable) =>
        from y in Enumerable.Range(0, walkable.GetLength(0))
        from x in Enumerable.Range(0, walkable.GetLength(1))
        where walkable[y, x]
        select new Vector2I(x, y);

    /// <summary>Whether the cells are one 4-connected area. No cell at all counts as one.</summary>
    public static bool IsOneArea(IEnumerable<Vector2I> cells)
    {
        var all = new HashSet<Vector2I>(cells);
        var seen = new HashSet<Vector2I>();
        var pending = new Stack<Vector2I>(all.Take(1));
        while (pending.TryPop(out var cell))
        {
            if (!seen.Add(cell))
                continue;

            foreach (var next in Steps.Select(step => cell + step).Where(all.Contains))
                pending.Push(next);
        }

        return seen.Count == all.Count;
    }
}
