using System.Collections.Generic;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.MeshTerrain;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.MeshTerrain;

/// <summary>
/// The irregular mesh map's solves steer by no biome, so they leave out a ground that a biome keeps for itself: a
/// tile with a biome restriction that a biome's passable list names (#711). Any other tile stays in, which keeps the
/// map the mesh made before the forest and mountain grounds existed.
/// </summary>
[TestSuite]
public class MeshBiomeGroundsTest
{
    private static readonly BiomeSet Biomes = BiomeSet.From(new[]
    {
        Biome("plains", "base_grass7"),
        Biome("forest", "forest_moss")
    });

    [TestCase]
    public static void ARestrictedTileOnABiomesPassableListIsKept()
    {
        AssertBool(MeshBiomeGrounds.IsKeptForABiome(Tile("forest_moss", "forest"), Biomes)).IsTrue();
    }

    [TestCase]
    public static void AnUnrestrictedTileOnAPassableListStaysInTheMesh()
    {
        AssertBool(MeshBiomeGrounds.IsKeptForABiome(Tile("base_grass7", null), Biomes)).IsFalse();
    }

    [TestCase]
    public static void ARestrictedTileThatNoListNamesStaysInTheMesh()
    {
        // The tiles.json fallback catalog is made of such tiles: restricted, and named on no list.
        AssertBool(MeshBiomeGrounds.IsKeptForABiome(Tile("plains_grass_tall", "plains"), Biomes)).IsFalse();
    }

    private static BiomeDefinition Biome(string id, string groundId) => new()
    {
        Id = id,
        PassableTiles = new TilePool.Builder().Add(groundId).Build()
    };

    private static TileDefinition Tile(string id, string? onlyInBiome) => new(
        id,
        id,
        TilePassability.Passable,
        Vector2I.Zero,
        new TileDefinitionOptions
        {
            AllowedBiomes = onlyInBiome == null ? null : new HashSet<string> { onlyInBiome }
        });
}
