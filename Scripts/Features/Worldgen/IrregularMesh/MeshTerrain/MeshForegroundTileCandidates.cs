using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.MeshTerrain;

/// <summary>
/// Chooses which registry tiles direct mesh WFC may place on a vertex: terrain-layer tiles allowed
/// in at least one biome. Structures, decorations and effects are placed by their own systems.
/// </summary>
internal static class MeshForegroundTileCandidates
{
    internal static bool IsCandidate(TileDefinition tile) =>
        tile.Layer == TileLayer.Terrain && IsPlaceableOnMesh(tile);

    /// <summary>
    /// Whether the mesh map may draw the tile. A ground (a tile with no auto-tile variants) that only some biomes
    /// allow is art from the ground list of those biomes on the grid map (snow for tundra, water for water). The mesh
    /// map steers by no biome list, so it would draw that ground in every biome; it places only the grounds that
    /// every biome allows, which keeps its terrain what it was before those grounds joined the catalog (#712).
    /// </summary>
    internal static bool IsPlaceableOnMesh(TileDefinition tile) =>
        tile.HasAutoTileVariants || tile.AllowedBiomes == null;

    internal static HashSet<string> Collect(ITileCatalog tiles, IEnumerable<string> biomeIds)
    {
        var ids = biomeIds.ToList();

        return tiles.GetAllTiles()
            .Where(IsCandidate)
            .Where(tile => ids.Any(tile.IsAllowedInBiome))
            .Select(tile => tile.Id)
            .ToHashSet();
    }
}
