using System;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>Where the world map's 2D camera looks, how far it zooms, and how big its viewport is.</summary>
internal static class WorldMapCameraMath
{
    /// <summary>The centre of a viewport, where the camera looks while the biome preview shows.</summary>
    internal static Vector2 PreviewCenter(Vector2I viewportSize) => new(viewportSize.X / 2f, viewportSize.Y / 2f);

    /// <summary>The viewport size that holds a map of this size, with a one tile margin on the far sides.</summary>
    internal static Vector2I ViewportSizeFor(Vector2I mapSize, int tileSize) =>
        new((mapSize.X + 1) * tileSize, (mapSize.Y + 1) * tileSize);

    /// <summary>
    /// The centre and zoom that fit the drawn cells of the terrain layer into the viewport, or null when the layer
    /// draws nothing. The terrain layer sits half a tile up and left of the grid, so the drawn map's centre moves with
    /// the layer's position.
    /// </summary>
    internal static (Vector2 Center, Vector2 Zoom)? Fit(
        Vector2 layerPosition, Rect2I usedRect, int tileSize, Vector2I viewportSize)
    {
        if (usedRect.Size == Vector2I.Zero)
            return null;

        var center = layerPosition + new Vector2(
            usedRect.Position.X * tileSize + usedRect.Size.X * tileSize / 2f,
            usedRect.Position.Y * tileSize + usedRect.Size.Y * tileSize / 2f);

        var zoomX = viewportSize.X / (float)(usedRect.Size.X * tileSize);
        var zoomY = viewportSize.Y / (float)(usedRect.Size.Y * tileSize);
        var zoom = MathF.Min(zoomX, zoomY);
        return (center, new Vector2(zoom, zoom));
    }
}
