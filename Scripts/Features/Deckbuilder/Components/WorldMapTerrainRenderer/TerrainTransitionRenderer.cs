using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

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

        if (mapData.BackgroundLayer == null || mapData.ForegroundLayer == null)
        {
            ILog.Print("[DUAL-GRID] No terrain data available, skipping dual-grid rendering");
            return;
        }

        var builder = new DualGridOverlayBuilder(
            _tileRegistry,
            DualGridOverlayBuilder.ResolveDefaultPassableTileId(_tileRegistry));
        var overlays = builder.Build(mapData.BackgroundLayer, mapData.ForegroundLayer, mapData.Size);
        if (overlays.Count == 0)
        {
            ILog.Print("[DUAL-GRID] No terrain data available, skipping dual-grid rendering");
            return;
        }

        DualGridDiagnostics.LogSummary(overlays);
        DualGridDiagnostics.ValidateBitmaskConsistency(overlays, mapData.Size.X + 1, mapData.Size.Y + 1);

        _terrainLayer.Position = DualGridLayerOffset(_terrainLayer.TileSet);
        var state = new RenderState();

        foreach (var (position, (baseTileId, topTileId, bitmask)) in overlays)
            RenderOverlay(position, baseTileId, topTileId, bitmask, state);

        var atlasStatus = _resolver.UsingCompiledAtlas
            ? "compiled atlas"
            : "FALLBACK (no compiled atlas)";
        ILog.Print(
            $"[DUAL-GRID] Rendered {state.TilesRendered} terrain tiles ({state.TransitionsResolved} transitions) " +
            $"using {atlasStatus}");

        if (state.MissingTileIds.Count > 0)
            ILog.Print($"[DUAL-GRID] WARNING: Missing tiles: {string.Join(", ", state.MissingTileIds)}");
    }

    /// <summary>
    /// Where the terrain layer sits so its visual tiles land on the data grid. Visual tile (x, y) samples data cells
    /// (x - 1, y - 1) to (x, y), so it belongs on the corner those cells share: half a tile up and left of the cell
    /// at (x, y), where the decoration layer, the fog and the player token draw that cell.
    /// </summary>
    internal static Vector2 DualGridLayerOffset(TileSet? tileSet)
    {
        return tileSet == null ? Vector2.Zero : -(Vector2)tileSet.TileSize / 2f;
    }

    private void RenderOverlay(
        Vector2I position,
        string baseTileId,
        string topTileId,
        int bitmask,
        RenderState state)
    {
        var baseTile = _tileRegistry!.GetTile(baseTileId);
        var topTile = _tileRegistry.GetTile(topTileId);
        if (baseTile == null)
        {
            state.MissingTileIds.Add(baseTileId);
            return;
        }

        var coordinates = _resolver.Resolve(
            baseTile,
            topTile,
            baseTileId,
            topTileId,
            bitmask,
            ref state.TransitionsResolved);
        var variant = (topTile ?? baseTile).GetVariantDefinition(bitmask);
        var renderPosition = variant.HasValue && variant.Value.HasOffset
            ? position + variant.Value.Offset
            : position;
        AtlasCells.Set(_terrainLayer!, renderPosition, coordinates.SourceId, coordinates.AtlasCoords);
        state.TilesRendered++;
    }

    private sealed class RenderState
    {
        public int TilesRendered;
        public int TransitionsResolved;
        public HashSet<string> MissingTileIds { get; } = new();
    }
}
