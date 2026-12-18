using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>Paints the terrain layer with what <see cref="TerrainTransitionPlan"/> decides it shows.</summary>
internal sealed class TerrainTransitionRenderer
{
    private readonly TileMapLayer? _terrainLayer;
    private readonly ITileRegistry? _tileRegistry;
    private readonly ITerrainTransitionResolver _resolver;

    public TerrainTransitionRenderer(
        TileMapLayer? terrainLayer,
        ITileRegistry? tileRegistry,
        ITerrainTransitionResolver transitionResolver)
    {
        _terrainLayer = terrainLayer;
        _tileRegistry = tileRegistry;
        _resolver = transitionResolver;
    }

    public void Render(IGridMap mapData)
    {
        if (_terrainLayer == null || _tileRegistry == null)
            return;

        var drawing = TerrainTransitionPlan.Plan(mapData, _tileRegistry, _resolver);
        if (drawing.HasTerrain)
            _terrainLayer.Position = TerrainTransitionPlan.LayerOffset(_terrainLayer.TileSet?.TileSize);

        foreach (var (cell, sourceId, atlasCoords) in drawing.Cells)
            AtlasCells.Set(_terrainLayer, cell, sourceId, atlasCoords);

        foreach (var line in drawing.Report)
            ILog.Print(line);
    }
}
