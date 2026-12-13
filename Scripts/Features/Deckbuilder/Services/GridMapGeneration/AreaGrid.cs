using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// The walkable areas of a grid map: the area each walkable cell is in (numbered in scan order), the blocked cells,
/// and which cells are joined so far. Cells are visited in a fixed order, so the same grid always gives the same result.
/// </summary>
internal sealed class AreaGrid
{
    private const int Blocked = -1;

    private static readonly Vector2I[] Steps = { Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up };

    private readonly int[,] _area;
    private readonly bool[,] _joined;
    private readonly List<int> _sizes = new();

    /// <param name="walkable">Whether each cell can be walked on, indexed as [row, column].</param>
    public AreaGrid(bool[,] walkable)
    {
        _area = new int[walkable.GetLength(0), walkable.GetLength(1)];
        _joined = new bool[_area.GetLength(0), _area.GetLength(1)];
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
            _area[y, x] = Blocked;

        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
            LabelFrom(walkable, new Vector2I(x, y));
    }

    public int AreaCount => _sizes.Count;

    public int Height => _area.GetLength(0);

    public int Width => _area.GetLength(1);

    public bool IsBlocked(Vector2I cell) => _area[cell.Y, cell.X] == Blocked;

    public bool IsJoined(Vector2I cell) => _joined[cell.Y, cell.X];

    public int AreaOf(Vector2I cell) => _area[cell.Y, cell.X];

    /// <summary>The cells next to a cell that lie inside the grid, right, down, left and then up.</summary>
    public IEnumerable<Vector2I> NeighboursOf(Vector2I cell)
    {
        foreach (var step in Steps)
        {
            var next = cell + step;
            if (next.X >= 0 && next.Y >= 0 && next.X < Width && next.Y < Height)
                yield return next;
        }
    }

    /// <summary>The joined cells in scan order.</summary>
    public IEnumerable<Vector2I> JoinedCells()
    {
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (_joined[y, x])
                yield return new Vector2I(x, y);
        }
    }

    /// <summary>Joins the largest area, the first one in scan order when two tie.</summary>
    public void JoinLargest()
    {
        var largest = 0;
        for (var area = 1; area < _sizes.Count; area++)
            largest = _sizes[area] > _sizes[largest] ? area : largest;

        JoinArea(largest);
    }

    public void JoinArea(int area)
    {
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
            _joined[y, x] |= _area[y, x] == area;
    }

    /// <summary>Turns a blocked cell into part of an area, joined.</summary>
    public void Open(Vector2I cell, int area)
    {
        _area[cell.Y, cell.X] = area;
        _joined[cell.Y, cell.X] = true;
    }

    private void LabelFrom(bool[,] walkable, Vector2I start)
    {
        if (IsUnlabelledWalkable(walkable, start))
            _sizes.Add(Flood(walkable, start, _sizes.Count));
    }

    /// <summary>Numbers every walkable cell that connects to the start as one area, and returns how many there are.</summary>
    private int Flood(bool[,] walkable, Vector2I start, int area)
    {
        var size = 0;
        var pending = new Queue<Vector2I>();
        _area[start.Y, start.X] = area;
        pending.Enqueue(start);
        while (pending.Count > 0)
        {
            size++;
            foreach (var next in NeighboursOf(pending.Dequeue()))
            {
                if (!IsUnlabelledWalkable(walkable, next))
                    continue;

                _area[next.Y, next.X] = area;
                pending.Enqueue(next);
            }
        }

        return size;
    }

    private bool IsUnlabelledWalkable(bool[,] walkable, Vector2I cell) =>
        walkable[cell.Y, cell.X] && IsBlocked(cell);
}
