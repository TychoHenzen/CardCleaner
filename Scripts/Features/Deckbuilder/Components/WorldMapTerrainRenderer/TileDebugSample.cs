using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>The lines the world map logs once: the atlas tile the registry gives the first map tiles.</summary>
internal static class TileDebugSample
{
    private const int SampleCount = 10;

    internal static IReadOnlyList<string> Lines(
        ITileRegistry? registry, bool hasTerrainLayer, IGridMap map, TileRenderInfoResolver tiles)
    {
        var lines = new List<string>
        {
            "[TILE DEBUG] === Tile Rendering Debug ===",
            $"[TILE DEBUG] TileRegistry available: {registry != null}",
            $"[TILE DEBUG] TerrainLayer available: {hasTerrainLayer}"
        };

        foreach (var tile in registry?.GetAllTiles() ?? [])
        {
            lines.Add(
                $"[TILE DEBUG] Registered: id='{tile.Id}' sourceId={tile.SourceId} " +
                $"atlas={tile.AtlasCoords} passable={tile.IsPassable}");
        }

        var sampled = 0;
        for (var y = 0; y < map.Size.Y && sampled < SampleCount; y++)
        for (var x = 0; x < map.Size.X && sampled < SampleCount; x++)
        {
            var tileId = map.GetTileId(new Vector2I(x, y));
            var (sourceId, atlasCoords) = tiles.Resolve(tileId);
            lines.Add($"[TILE DEBUG] Map[{x},{y}] = '{tileId}' -> sourceId={sourceId} atlas={atlasCoords}");
            sampled++;
        }

        return lines;
    }
}
