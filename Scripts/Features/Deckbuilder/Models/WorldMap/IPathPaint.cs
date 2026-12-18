using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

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
