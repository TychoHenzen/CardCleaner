using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>Paints the decoration, structure and effect layers as <see cref="NonTerrainTilePlan"/> decides.</summary>
internal sealed class NonTerrainTileRenderer
{
    private readonly TileMapLayer? _decorationLayer;
    private readonly TileMapLayer? _structureLayer;
    private readonly TileMapLayer? _effectLayer;
    private readonly TileRenderInfoResolver _tileInfoResolver;

    public NonTerrainTileRenderer(
        TileMapLayer? decorationLayer,
        TileMapLayer? structureLayer,
        TileMapLayer? effectLayer,
        TileRenderInfoResolver tileInfoResolver)
    {
        _decorationLayer = decorationLayer;
        _structureLayer = structureLayer;
        _effectLayer = effectLayer;
        _tileInfoResolver = tileInfoResolver;
    }

    public void Render(IGridMap mapData)
    {
        SetLayerPositions();

        var drawing = NonTerrainTilePlan.Plan(mapData, _tileInfoResolver, layer => GetTargetLayer(layer) != null);
        foreach (var (layer, cell, sourceId, atlasCoords) in drawing.Cells)
            AtlasCells.Set(GetTargetLayer(layer)!, cell, sourceId, atlasCoords);

        if (drawing.Report != null)
            ILog.Print(drawing.Report);
    }

    private void SetLayerPositions()
    {
        if (_decorationLayer != null) _decorationLayer.Position = Vector2.Zero;
        if (_structureLayer != null) _structureLayer.Position = Vector2.Zero;
        if (_effectLayer != null) _effectLayer.Position = Vector2.Zero;
    }

    private TileMapLayer? GetTargetLayer(TileLayer layer) => layer switch
    {
        TileLayer.Decoration => _decorationLayer,
        TileLayer.Structure => _structureLayer,
        TileLayer.Effects => _effectLayer,
        _ => null
    };
}
