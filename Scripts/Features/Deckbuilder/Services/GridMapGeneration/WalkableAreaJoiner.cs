using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// Finds the blocked cells to open so that all the walkable ground of a finished grid map is one 4-connected area.
/// The largest area stays as it is, and each other area is joined to it along the path through the fewest blocked
/// cells. It reads no random numbers, and cells and neighbours are visited in a fixed order, so the same grid always
/// gives the same cells.
/// </summary>
internal static class WalkableAreaJoiner
{
    private const int Blocked = -1;

    private static readonly Vector2I[] Steps =
    {
        Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up
    };

    /// <summary>
    /// The blocked cells to open, in the order they are opened. Empty when the walkable cells already form one area,
    /// or when none is walkable.
    /// </summary>
    /// <param name="walkable">Whether each cell can be walked on, indexed as [row, column].</param>
    public static List<Vector2I> FindCellsToOpen(bool[,] walkable)
    {
        var opened = new List<Vector2I>();
        var area = LabelAreas(walkable, out var areaSizes);
        if (areaSizes.Count <= 1)
            return opened;

        var joined = MarkLargestArea(area, areaSizes);
        for (var remaining = areaSizes.Count - 1; remaining > 0; remaining--)
        {
            var path = ShortestPathToUnjoinedArea(area, joined, out var reached);
            foreach (var cell in path)
            {
                opened.Add(cell);
                area[cell.Y, cell.X] = area[reached.Y, reached.X];
                joined[cell.Y, cell.X] = true;
            }

            JoinArea(area, joined, area[reached.Y, reached.X]);
        }

        return opened;
    }

    /// <summary>
    /// Gives every walkable cell the number of its area, counted in scan order, and every blocked cell
    /// <see cref="Blocked"/>.
    /// </summary>
    private static int[,] LabelAreas(bool[,] walkable, out List<int> areaSizes)
    {
        var height = walkable.GetLength(0);
        var width = walkable.GetLength(1);
        var area = new int[height, width];
        areaSizes = new List<int>();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            area[y, x] = Blocked;

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            if (!walkable[y, x] || area[y, x] != Blocked)
                continue;

            areaSizes.Add(FloodArea(walkable, area, new Vector2I(x, y), areaSizes.Count));
        }

        return area;
    }

    private static int FloodArea(bool[,] walkable, int[,] area, Vector2I start, int label)
    {
        var queue = new Queue<Vector2I>();
        area[start.Y, start.X] = label;
        queue.Enqueue(start);
        var size = 0;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            size++;
            foreach (var step in Steps)
            {
                var next = cell + step;
                if (!IsInside(area, next) || !walkable[next.Y, next.X] || area[next.Y, next.X] != Blocked)
                    continue;

                area[next.Y, next.X] = label;
                queue.Enqueue(next);
            }
        }

        return size;
    }

    /// <summary>Marks the cells of the largest area, the first one in scan order when two tie.</summary>
    private static bool[,] MarkLargestArea(int[,] area, List<int> areaSizes)
    {
        var largest = 0;
        for (var label = 1; label < areaSizes.Count; label++)
        {
            if (areaSizes[label] > areaSizes[largest])
                largest = label;
        }

        var joined = new bool[area.GetLength(0), area.GetLength(1)];
        JoinArea(area, joined, largest);
        return joined;
    }

    private static void JoinArea(int[,] area, bool[,] joined, int label)
    {
        for (var y = 0; y < area.GetLength(0); y++)
        for (var x = 0; x < area.GetLength(1); x++)
        {
            if (area[y, x] == label)
                joined[y, x] = true;
        }
    }

    /// <summary>
    /// Walks outward from the joined cells until it reaches a walkable cell outside them. Entering a walkable cell
    /// costs nothing and entering a blocked cell costs one, so the first walkable cell outside the joined cells that
    /// it reaches is the nearest by blocked cells. Returns the blocked cells between the joined cells and that cell.
    /// </summary>
    private static List<Vector2I> ShortestPathToUnjoinedArea(int[,] area, bool[,] joined, out Vector2I reached)
    {
        var height = area.GetLength(0);
        var width = area.GetLength(1);
        var cost = new int[height, width];
        var from = new Vector2I[height, width];
        var current = new Queue<Vector2I>();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            cost[y, x] = int.MaxValue;
            if (!joined[y, x])
                continue;

            cost[y, x] = 0;
            current.Enqueue(new Vector2I(x, y));
        }

        var next = new Queue<Vector2I>();
        var level = 0;
        while (current.Count > 0)
        {
            while (current.Count > 0)
            {
                var cell = current.Dequeue();
                if (cost[cell.Y, cell.X] != level)
                    continue;

                if (area[cell.Y, cell.X] != Blocked && !joined[cell.Y, cell.X])
                {
                    reached = cell;
                    return TracePath(area, joined, from, cell);
                }

                Spread(area, cost, from, cell, level, current, next);
            }

            (current, next) = (next, current);
            level++;
        }

        // Unreachable: a grid with a second walkable area has a path of cells between the two.
        reached = default;
        return new List<Vector2I>();
    }

    private static void Spread(
        int[,] area,
        int[,] cost,
        Vector2I[,] from,
        Vector2I cell,
        int level,
        Queue<Vector2I> sameLevel,
        Queue<Vector2I> nextLevel)
    {
        foreach (var step in Steps)
        {
            var neighbour = cell + step;
            if (!IsInside(area, neighbour))
                continue;

            var enterCost = area[neighbour.Y, neighbour.X] == Blocked ? 1 : 0;
            if (level + enterCost >= cost[neighbour.Y, neighbour.X])
                continue;

            cost[neighbour.Y, neighbour.X] = level + enterCost;
            from[neighbour.Y, neighbour.X] = cell;
            (enterCost == 0 ? sameLevel : nextLevel).Enqueue(neighbour);
        }
    }

    private static List<Vector2I> TracePath(int[,] area, bool[,] joined, Vector2I[,] from, Vector2I reached)
    {
        var path = new List<Vector2I>();
        var cell = from[reached.Y, reached.X];
        while (!joined[cell.Y, cell.X])
        {
            if (area[cell.Y, cell.X] == Blocked)
                path.Add(cell);
            cell = from[cell.Y, cell.X];
        }

        path.Reverse();
        return path;
    }

    private static bool IsInside(int[,] grid, Vector2I cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.Y < grid.GetLength(0) && cell.X < grid.GetLength(1);
}
