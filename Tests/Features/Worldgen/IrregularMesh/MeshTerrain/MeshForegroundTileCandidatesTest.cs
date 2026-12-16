using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.MeshTerrain;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.MeshTerrain;

/// <summary>
/// Direct mesh WFC may only place terrain-layer tiles; structures and decorations are placed elsewhere.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MeshForegroundTileCandidatesTest
{
    private BiomeRegistry _biomes = null!;

    [BeforeTest]
    public void Setup()
    {
        _biomes = new BiomeRegistry();
        _biomes.RegisterDefaultBiomes(new GodotAssetPaths());
    }

    private static TileRegistry MixedLayerRegistry()
    {
        var registry = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());
        registry.Clear();
        registry.RegisterTile(Tile("grass", TileLayer.Terrain));
        registry.RegisterTile(Tile("dirt", TileLayer.Terrain));
        registry.RegisterTile(Tile("house", TileLayer.Structure));
        registry.RegisterTile(Tile("flowers", TileLayer.Decoration));
        registry.RegisterTile(Tile("sparkles", TileLayer.Effects));
        return registry;
    }

    private static TileDefinition Tile(
        string id, TileLayer layer, IReadOnlySet<string>? allowedBiomes = null, Vector2I?[]? autoTileVariants = null) =>
        new(id, id, TilePassability.Passable, Vector2I.Zero, new TileDefinitionOptions
        {
            Layer = layer, AllowedBiomes = allowedBiomes, AutoTileVariants = autoTileVariants
        });

    [TestCase]
    public void OnlyTerrainLayerTilesAreCandidates()
    {
        var candidates = MeshForegroundTileCandidates.Collect(
            TileCatalogData.From(MixedLayerRegistry()), _biomes.ToBiomeSet().Ids);

        AssertThat(candidates.OrderBy(id => id).ToList()).IsEqual(new[] { "dirt", "grass" }.ToList());
    }

    [TestCase]
    public void AGroundThatOnlySomeBiomesAllowIsLeftToTheGridMapButAnAutoTileIsNot()
    {
        var registry = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());
        registry.Clear();
        registry.RegisterTile(Tile("grass", TileLayer.Terrain));
        registry.RegisterTile(Tile("snow", TileLayer.Terrain, allowedBiomes: new HashSet<string> { "tundra" }));
        registry.RegisterTile(Tile(
            "mound", TileLayer.Terrain, allowedBiomes: new HashSet<string> { "plains" },
            autoTileVariants: new Vector2I?[] { Vector2I.Zero }));

        var catalog = TileCatalogData.From(registry);
        var candidates = MeshForegroundTileCandidates.Collect(catalog, _biomes.ToBiomeSet().Ids);

        AssertThat(candidates.OrderBy(id => id).ToList()).IsEqual(new[] { "grass", "mound" }.ToList());
        AssertThat(MeshForegroundTileCandidates.IsPlaceableOnMesh(registry.GetTile("snow")!)).IsFalse();
    }

    [TestCase]
    public void TheShippedSnowAndWaterGroundsAreNotCandidatesButThePlainGroundsAre()
    {
        var registry = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());

        var candidates = MeshForegroundTileCandidates.Collect(TileCatalogData.From(registry), _biomes.ToBiomeSet().Ids);

        AssertThat(candidates.Where(id => id.StartsWith("base_snow") || id.StartsWith("base_water")).ToList())
            .IsEmpty();
        AssertThat(candidates.Contains("base_grass1")).IsTrue();
        AssertThat(candidates.Contains("base_sand1")).IsTrue();
    }

    [TestCase]
    public void TheShippedRegistryYieldsTerrainTilesOnly()
    {
        var registry = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());

        var candidates = MeshForegroundTileCandidates.Collect(TileCatalogData.From(registry), _biomes.ToBiomeSet().Ids);

        var offenders = candidates.Where(id => registry.GetTile(id)!.Layer != TileLayer.Terrain).ToList();
        AssertInt(candidates.Count).IsGreater(0);
        AssertInt(offenders.Count).IsEqual(0);
    }
}
