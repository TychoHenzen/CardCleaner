using System.Collections.Generic;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Draws the exploration path and target onto the overlay layer, as <see cref="IPathPaint"/> says.
/// </summary>
internal sealed class PathDebugOverlay
{
    private readonly IPathPaint _paint = PathPaints.Create();

    internal void ForgetRenderedTiles() => _paint.Forget();

    internal void Show(
        TileMapLayer overlayLayer,
        WorldMapTerrainRenderer terrainRenderer,
        IReadOnlyList<Vector2I> path,
        Vector2I? target)
    {
        var repaint = _paint.Replace(path, target);
        foreach (var cell in repaint.Erase)
            overlayLayer.EraseCell(cell);

        foreach (var (cell, tileId) in repaint.Paint)
        {
            var (sourceId, atlasCoords) = terrainRenderer.GetTileRenderInfo(tileId);
            AtlasCells.Set(overlayLayer, cell, sourceId, atlasCoords);
        }
    }
}
