using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Where a grid cell sits on the world map's 2D canvas. The fog, the biome tint, the enemy markers and the player
/// token all draw a cell at its centre.
/// </summary>
internal static class TileGeometry
{
    /// <summary>The canvas position of the centre of a cell.</summary>
    internal static Vector2 CellCenter(Vector2I cell, int tileSize) =>
        new(cell.X * tileSize + tileSize / 2, cell.Y * tileSize + tileSize / 2);

    /// <summary>The cell whose centre is at a canvas position, rounded to the nearest cell.</summary>
    internal static Vector2I CellAtCenter(Vector2 center, int tileSize) => new(
        (int)MathF.Round((center.X - tileSize / 2f) / tileSize),
        (int)MathF.Round((center.Y - tileSize / 2f) / tileSize));

    /// <summary>The index of the first centre that belongs to this cell, or -1 when none does.</summary>
    internal static int IndexOfCell(IReadOnlyList<Vector2> centers, Vector2I cell, int tileSize)
    {
        for (var i = 0; i < centers.Count; i++)
        {
            if (CellAtCenter(centers[i], tileSize) == cell)
                return i;
        }

        return -1;
    }
}
