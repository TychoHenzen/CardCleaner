using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using CardCleaner.Tests.Mocks;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// The irregular mesh map leaves out the grounds that belong to a biome (#713), so a ground added for a biome of the
/// grid map leaves the mesh map as it was. A biome ground is a tile that the tile data restricts to biomes and that a
/// biome's passable list names.
/// </summary>
[TestSuite]
public class MeshTileScopeTest
{
    private const string Universal = "base_grass";
    private const string Mud = "marsh_mud_a";
    private const string Moss = "marsh_moss_a";
    private const string Unlisted = "marsh_unlisted";

    [TestCase]
    public static void ABiomeGroundIsARestrictedTileThatAPassableListNames()
    {
        var biomes = BiomeSet.From(new[]
        {
            Biome("plains", Pool(Universal)),
            Biome("swamp", Pool(Mud, Moss)),
        });

        var grounds = MeshTileScope.BiomeGrounds(Catalog(), biomes);

        AssertThat(grounds.OrderBy(id => id).ToArray()).IsEqual(new[] { Moss, Mud });
    }

    [TestCase]
    public static void ARestrictedTileNoListNamesAndAUniversalTileOnAListStayMeshTiles()
    {
        var biomes = BiomeSet.From(new[] { Biome("plains", Pool(Universal)), Biome("swamp", Pool(Mud)) });

        var grounds = MeshTileScope.BiomeGrounds(Catalog(), biomes);

        AssertBool(grounds.Contains(Unlisted)).IsFalse();
        AssertBool(grounds.Contains(Universal)).IsFalse();
    }

    [TestCase]
    public static void ANameOnAListThatNoTileHasIsNoBiomeGround()
    {
        var biomes = BiomeSet.From(new[] { Biome("swamp", Pool("snow_drift")) });

        AssertThat(MeshTileScope.BiomeGrounds(Catalog(), biomes).Count).IsEqual(0);
    }

    [TestCase]
    public static void WithoutDropsEveryPairThatNamesALeftOutTileAndKeepsTheOrder()
    {
        var pairs = new List<(string tileA, string tileB)>
        {
            (Universal, "stone"), (Mud, Universal), ("stone", Moss), ("stone", Universal),
        };

        var kept = MeshTileScope.Without(pairs, new HashSet<string> { Mud, Moss });

        AssertThat(kept.ToArray()).IsEqual(new[] { (Universal, "stone"), ("stone", Universal) });
    }

    [TestCase]
    public static void WithoutNothingReturnsThePairsItself()
    {
        var pairs = new List<(string tileA, string tileB)> { (Universal, "stone") };

        AssertBool(ReferenceEquals(MeshTileScope.Without(pairs, new HashSet<string>()), pairs)).IsTrue();
    }

    [TestCase]
    public static void ACatalogWithoutTilesHasNoSuchTileAndKeepsTheOthersInOrder()
    {
        var scoped = TileCatalogScopes.Excluding(Catalog(), new HashSet<string> { Mud, Moss });

        AssertThat(scoped.GetAllTiles().Select(tile => tile.Id).ToArray())
            .IsEqual(new[] { Universal, "stone", Unlisted });
        AssertBool(scoped.GetTile(Mud) == null).IsTrue();
        AssertBool(scoped.GetTile(Universal) != null).IsTrue();
    }

    [TestCase]
    public static void ACatalogWithoutNoTilesIsTheCatalogItself()
    {
        var catalog = Catalog();

        AssertBool(ReferenceEquals(TileCatalogScopes.Excluding(catalog, new HashSet<string>()), catalog)).IsTrue();
    }

    [TestCase]
    public static void AVariationGroupLosesTheLeftOutVariantsAndIsDroppedBelowTwo()
    {
        var catalog = Catalog();

        var oneLeft = TileCatalogScopes.Excluding(catalog, new HashSet<string> { Mud });
        var noneLeft = TileCatalogScopes.Excluding(catalog, new HashSet<string> { Mud, Moss });

        AssertThat(catalog.GetAllVariationGroups().Count()).IsEqual(2);
        AssertThat(oneLeft.GetAllVariationGroups().Select(group => group.BaseName).ToArray())
            .IsEqual(new[] { "grass", "marsh" });
        AssertThat(oneLeft.GetAllVariationGroups().Single(group => group.BaseName == "marsh")
            .Variants.Select(variant => variant.TileId).ToArray()).IsEqual(new[] { Moss, Unlisted });
        AssertThat(noneLeft.GetAllVariationGroups().Select(group => group.BaseName).ToArray())
            .IsEqual(new[] { "grass" });
    }

    private static ITileCatalog Catalog()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(Ground(Universal));
        registry.RegisterTile(Ground("stone"));
        registry.RegisterTile(Ground(Mud, new HashSet<string> { "swamp" }));
        registry.RegisterTile(Ground(Moss, new HashSet<string> { "swamp" }));
        registry.RegisterTile(Ground(Unlisted, new HashSet<string> { "swamp" }));
        var catalog = TileCatalogData.From(registry);
        return new TileCatalogData(
            catalog.GetAllTiles(),
            new[]
            {
                new VariationGroup("grass", VariationMode.PerInstance, new[]
                {
                    new VariantWeight(Universal, 1f), new VariantWeight("stone", 1f),
                }),
                new VariationGroup("marsh", VariationMode.PerInstance, new[]
                {
                    new VariantWeight(Mud, 1f), new VariantWeight(Moss, 1f), new VariantWeight(Unlisted, 1f),
                }),
            });
    }

    private static TileDefinition Ground(string id, IReadOnlySet<string>? biomes = null) =>
        new(id, id, TilePassability.Passable, Vector2I.Zero, new TileDefinitionOptions { AllowedBiomes = biomes });

    private static TilePool Pool(params string[] tileIds)
    {
        var builder = new TilePool.Builder();
        foreach (var tileId in tileIds)
            builder.Add(tileId);
        return builder.Build();
    }

    private static BiomeDefinition Biome(string id, TilePool passable) =>
        new(id, new CardSignature(new float[8]), passable, TilePool.Empty);
}
