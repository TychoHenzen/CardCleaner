using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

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
