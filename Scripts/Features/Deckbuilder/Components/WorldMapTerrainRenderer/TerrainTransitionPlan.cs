using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the terrain layer, and the atlas tile it shows.</summary>
internal readonly record struct TerrainCell(Vector2I Cell, int SourceId, Vector2I AtlasCoords);

/// <summary>
/// What the terrain layer draws for a map, and the lines to log about it. A map without terrain data has none.
/// </summary>
internal sealed record TerrainDrawing(
    bool HasTerrain, IReadOnlyList<TerrainCell> Cells, IReadOnlyList<string> Report);

/// <summary>
/// Decides what the terrain layer shows for a map: the dual-grid overlay cells, the atlas tile each one resolves to,
/// and where a variant with an offset moves it.
/// </summary>
internal static class TerrainTransitionPlan
{
    private const string NoTerrainData = "[DUAL-GRID] No terrain data available, skipping dual-grid rendering";

    internal static TerrainDrawing Plan(IGridMap map, ITileRegistry registry, ITerrainTransitionResolver resolver)
    {
        if (map.BackgroundLayer == null || map.ForegroundLayer == null)
            return new TerrainDrawing(false, [], [NoTerrainData]);

        var builder = new DualGridOverlayBuilder(
            registry, DualGridOverlayBuilder.ResolveDefaultPassableTileId(registry));
        var overlays = builder.Build(map.BackgroundLayer, map.ForegroundLayer, map.Size);
        if (overlays.Count == 0)
            return new TerrainDrawing(false, [], [NoTerrainData]);

        DualGridDiagnostics.LogSummary(overlays);
        DualGridDiagnostics.ValidateBitmaskConsistency(overlays, map.Size.X + 1, map.Size.Y + 1);

        var cells = new List<TerrainCell>();
        var missing = new HashSet<string>();
        var transitionsResolved = 0;
        foreach (var (position, (baseTileId, topTileId, bitmask)) in overlays)
        {
            var baseTile = registry.GetTile(baseTileId);
            if (baseTile == null)
            {
                missing.Add(baseTileId);
                continue;
            }

            var topTile = registry.GetTile(topTileId);
            var coordinates = resolver.Resolve(
                baseTile, topTile, baseTileId, topTileId, bitmask, ref transitionsResolved);
            var variant = (topTile ?? baseTile).GetVariantDefinition(bitmask);
            var cell = variant.HasValue && variant.Value.HasOffset ? position + variant.Value.Offset : position;
            cells.Add(new TerrainCell(cell, coordinates.SourceId, coordinates.AtlasCoords));
        }

        return new TerrainDrawing(true, cells, ReportOf(cells.Count, transitionsResolved, resolver, missing));
    }

    /// <summary>
    /// Where the terrain layer sits so its visual tiles land on the data grid. Visual tile (x, y) samples data cells
    /// (x - 1, y - 1) to (x, y), so it belongs on the corner those cells share: half a tile up and left of the cell
    /// at (x, y), where the decoration layer, the fog and the player token draw that cell.
    /// </summary>
    internal static Vector2 LayerOffset(Vector2I? tileSize) =>
        tileSize is { } size ? -(Vector2)size / 2f : Vector2.Zero;

    private static List<string> ReportOf(
        int tilesRendered, int transitionsResolved, ITerrainTransitionResolver resolver, HashSet<string> missing)
    {
        var atlasStatus = resolver.UsingCompiledAtlas ? "compiled atlas" : "FALLBACK (no compiled atlas)";
        var report = new List<string>
        {
            $"[DUAL-GRID] Rendered {tilesRendered} terrain tiles ({transitionsResolved} transitions) " +
            $"using {atlasStatus}"
        };
        if (missing.Count > 0)
            report.Add($"[DUAL-GRID] WARNING: Missing tiles: {string.Join(", ", missing)}");
        return report;
    }
}
