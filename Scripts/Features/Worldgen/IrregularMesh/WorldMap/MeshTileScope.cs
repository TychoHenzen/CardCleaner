using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// The tiles and transition pairs the irregular mesh map draws from. The mesh map registers no biome list, and it draws
/// from every tile that any biome allows, so a ground that belongs to one biome would move it: the ground joins the
/// candidates of every cell and shifts the terrain type numbers of the tiles after it. The mesh map therefore leaves
/// out the biome grounds, and a ground added for a biome of the grid map leaves the mesh map as it was.
/// </summary>
internal static class MeshTileScope
{
    /// <summary>
    /// The grounds that belong to a biome: tiles that the tile data restricts to biomes (a Tiled <c>biome</c> flag)
    /// and that a biome's passable list names. A universal tile on a list, such as the plains grass, stays a mesh
    /// tile, and so does every tile of a catalog that no list names, such as the tiles.json fallback.
    /// </summary>
    internal static IReadOnlySet<string> BiomeGrounds(ITileCatalog tiles, BiomeSet biomes) =>
        biomes.Biomes
            .SelectMany(biome => biome.PassableTiles.GetAllTileIds())
            .Where(tileId => tiles.GetTile(tileId)?.AllowedBiomes != null)
            .ToHashSet();

    /// <summary>The pairs that name none of the tiles, in their order.</summary>
    internal static IReadOnlyList<(string tileA, string tileB)> Without(
        IReadOnlyList<(string tileA, string tileB)> pairs,
        IReadOnlySet<string> tileIds) =>
        tileIds.Count == 0
            ? pairs
            : pairs.Where(pair => !tileIds.Contains(pair.tileA) && !tileIds.Contains(pair.tileB)).ToList();
}
