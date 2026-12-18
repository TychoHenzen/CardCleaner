using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>One cell of the path overlay and the id of the tile it shows.</summary>
internal readonly record struct PathCell(Vector2I Cell, string TileId);

/// <summary>What the path overlay changes: the cells to erase first, then the cells to paint.</summary>
internal readonly record struct PathRepaint(IReadOnlyList<Vector2I> Erase, IReadOnlyList<PathCell> Paint);

/// <summary>
/// Remembers which cells the exploration path overlay painted, so the next path first erases them. The node paints
/// what it is told to.
/// </summary>
internal interface IPathPaint
{
    /// <summary>Forgets the painted cells, because the layer they were on was cleared.</summary>
    void Forget();

    /// <summary>Replaces the painted path and target cell with a new path and an optional target.</summary>
    PathRepaint Replace(IReadOnlyList<Vector2I> path, Vector2I? target);
}

internal static class PathPaints
{
    internal const string PathTileId = "debug_path";
    internal const string TargetTileId = "debug_target";

    internal static IPathPaint Create() => new PathPaint();

    private sealed class PathPaint : IPathPaint
    {
        private readonly HashSet<Vector2I> _painted = new();

        public void Forget() => _painted.Clear();

        public PathRepaint Replace(IReadOnlyList<Vector2I> path, Vector2I? target)
        {
            var erase = new List<Vector2I>(_painted);
            _painted.Clear();

            var paint = new List<PathCell>();
            foreach (var cell in path)
                paint.Add(new PathCell(cell, PathTileId));
            if (target is { } targetCell)
                paint.Add(new PathCell(targetCell, TargetTileId));

            foreach (var (cell, _) in paint)
                _painted.Add(cell);
            return new PathRepaint(erase, paint);
        }
    }
}
