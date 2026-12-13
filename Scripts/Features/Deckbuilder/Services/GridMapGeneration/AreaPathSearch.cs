using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>The nearest walkable cell outside the joined cells, and the blocked cells between them and it.</summary>
internal readonly record struct AreaPath(Vector2I Reached, List<Vector2I> BlockedCells);

/// <summary>
/// Walks outward from the joined cells of an <see cref="AreaGrid"/> until it reaches a walkable cell outside them.
/// Entering a walkable cell costs nothing and entering a blocked cell costs one, so the first walkable cell outside the
/// joined cells that it reaches is the nearest by blocked cells.
/// </summary>
internal sealed class AreaPathSearch
{
    private readonly AreaGrid _grid;
    private readonly int[,] _cost;
    private readonly Vector2I[,] _from;
    private Queue<Vector2I> _thisLevel = new();
    private Queue<Vector2I> _nextLevel = new();

    public AreaPathSearch(AreaGrid grid)
    {
        _grid = grid;
        _cost = new int[grid.Height, grid.Width];
        _from = new Vector2I[grid.Height, grid.Width];
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            _cost[y, x] = int.MaxValue;

        foreach (var cell in grid.JoinedCells())
        {
            _cost[cell.Y, cell.X] = 0;
            _thisLevel.Enqueue(cell);
        }
    }

    /// <summary>The nearest unjoined walkable cell, or null when there is none.</summary>
    public AreaPath? Run()
    {
        for (var level = 0; _thisLevel.Count > 0; level++)
        {
            var reached = ExpandLevel(level);
            if (reached.HasValue)
                return new AreaPath(reached.Value, BlockedCellsTo(reached.Value));

            (_thisLevel, _nextLevel) = (_nextLevel, _thisLevel);
        }

        return null;
    }

    private Vector2I? ExpandLevel(int level)
    {
        while (_thisLevel.Count > 0)
        {
            var cell = _thisLevel.Dequeue();
            if (_cost[cell.Y, cell.X] != level)
                continue;

            if (!_grid.IsBlocked(cell) && !_grid.IsJoined(cell))
                return cell;

            Spread(cell, level);
        }

        return null;
    }

    private void Spread(Vector2I cell, int level)
    {
        foreach (var next in _grid.NeighboursOf(cell))
        {
            var cost = level + (_grid.IsBlocked(next) ? 1 : 0);
            if (cost >= _cost[next.Y, next.X])
                continue;

            _cost[next.Y, next.X] = cost;
            _from[next.Y, next.X] = cell;
            (cost == level ? _thisLevel : _nextLevel).Enqueue(next);
        }
    }

    private List<Vector2I> BlockedCellsTo(Vector2I reached)
    {
        // Every cell on the way back that is not joined was expanded, so it is blocked: a walkable cell outside the
        // joined ones would have ended the search where it was reached.
        var cells = new List<Vector2I>();
        for (var cell = _from[reached.Y, reached.X]; !_grid.IsJoined(cell); cell = _from[cell.Y, cell.X])
            cells.Add(cell);

        cells.Reverse();
        return cells;
    }
}
