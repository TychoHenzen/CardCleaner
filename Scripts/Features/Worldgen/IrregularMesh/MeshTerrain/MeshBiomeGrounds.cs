using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.MeshTerrain;

/// <summary>
/// Tells the irregular mesh map's solves which tiles they must leave out. Neither solve steers by biome, so a ground
/// that a biome keeps for itself would show in the cells of every other biome. The grid map draws such a ground in its
/// own biome's cells only, through <c>BiomeGroundListConstraint</c>.
/// </summary>
internal static class MeshBiomeGrounds
{
    /// <summary>
    /// Whether a biome keeps the tile for itself: the tile carries a biome restriction and a biome's passable list
    /// names it. A tile with no restriction, such as base_grass7 on the plains list, stays in the mesh, and so does a
    /// restricted tile that no list names (every restricted tile of the tiles.json fallback catalog).
    /// </summary>
    internal static bool IsKeptForABiome(TileDefinition tile, BiomeSet biomes) =>
        tile.AllowedBiomes != null
        && biomes.Biomes.Any(biome => biome.PassableTiles.GetAllTileIds().Contains(tile.Id));
}
