using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneratorScenarios;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The ground layer of a grid map, the bottom layer that bushes and mounds sit on, draws the tiles on the passable
/// list of the biome each cell falls in (#710). The maps are made from the tile data the game ships: the Tiled
/// catalog, the biome lists of tiles.json and the compiled transition pairs, through the pipeline that
/// GridTerrainPhase builds.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GridMapGroundByBiomeTest
{
    private const ulong Seed = 20260613;
    private const string JsonCatalog = "res://Data/Tiles/tiles.json";
    private static readonly Vector2I Size = new(30, 20);

    private static readonly Lazy<TileCatalogData> TiledCatalog =
        new(() => TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())));

    private static readonly Lazy<BiomeSet> Biomes = new(() =>
    {
        var registry = new BiomeRegistry();
        registry.RegisterDefaultBiomes(new GodotAssetPaths());
        return registry.ToBiomeSet();
    });

    [TestCase(Timeout = 120000)]
    public static void AllPlainsAndAllDesertMapsDrawOnlyTheirOwnGrounds()
    {
        var plainsMap = GenerateMap(TiledCatalog.Value, Size, "plains");
        var desertMap = GenerateMap(TiledCatalog.Value, Size, "desert");

        AssertThat(BiomesOn(plainsMap)).IsEqual(new[] { "plains" });
        AssertThat(BiomesOn(desertMap)).IsEqual(new[] { "desert" });
        var plainsGround = GroundOf(plainsMap);
        var desertGround = GroundOf(desertMap);
        AssertThat(plainsGround.Except(ListOf("plains")).ToArray()).IsEmpty();
        AssertThat(desertGround.Except(ListOf("desert")).ToArray()).IsEmpty();
        AssertThat(plainsGround.Count).IsGreater(1);
        AssertThat(desertGround.Count).IsGreater(1);
        AssertThat(plainsGround.Intersect(desertGround).ToArray()).IsEmpty();
    }

    [TestCase(Timeout = 120000)]
    public static void ASeededMapIsTheSameMapEveryTime()
    {
        var first = GenerateMap(TiledCatalog.Value, Size, "plains");
        var second = GenerateMap(TiledCatalog.Value, Size, "plains");

        AssertThat(Rows(second.BackgroundLayer!)).IsEqual(Rows(first.BackgroundLayer!));
        AssertThat(Rows(second.ForegroundLayer!)).IsEqual(Rows(first.ForegroundLayer!));
    }

    [TestCase(Timeout = 120000)]
    public static void WithoutTheTiledMapTheJsonCatalogStillMakesTheMapItMadeBefore()
    {
        var registry = new TileRegistry();
        TileCatalogLoad.LoadInto(registry, new GodotAssetPaths(), new NoCompiledAtlas(), JsonCatalog);
        var catalog = TileCatalogData.From(registry);
        var small = new Vector2I(12, 8);

        // tiles.json holds none of the names on the biome lists, so the lists steer nothing and the ground is the
        // ground the solve draws without them.
        var map = GenerateMap(catalog, small, "plains");
        var withoutLists = GenerateMap(catalog, small, "plains", withGroundLists: false);

        AssertThat(map.Size).IsEqual(small);
        AssertThat(Cells(map.BackgroundLayer!).All(id => catalog.GetTile(id) != null)).IsTrue();
        AssertThat(Rows(map.BackgroundLayer!)).IsEqual(Rows(withoutLists.BackgroundLayer!));
        AssertThat(Rows(map.ForegroundLayer!)).IsEqual(Rows(withoutLists.ForegroundLayer!));
    }

    /// <summary>
    /// Builds the grid map the way GridTerrainPhase builds it, with every cell in <paramref name="biomeId"/>. With
    /// <paramref name="withGroundLists"/> false, the biome lists are left out of the ground phase.
    /// </summary>
    private static SimpleMapData GenerateMap(
        TileCatalogData catalog, Vector2I size, string biomeId, bool withGroundLists = true)
    {
        var biomes = Biomes.Value;
        var rng = RandomSources.Create(Seed);
        var gradient = new ConstantBiomeGradient(biomes.Get(biomeId)!.AffinitySignature);
        var biomeProvider = BiomeMaps.Create(
            biomes, gradient.GetSignatureAt, size, catalog.GetDefaultPassableTileId(), catalog.GetDefaultSolidTileId());
        IWfcMapGenerator wfc = WfcMapGenerator.Factory.Build(CompiledTransitionPairs.Load().Pairs, catalog);

        return GridTerrainPhase
            .CreatePipeline(rng, biomeProvider, catalog, withGroundLists ? wfc : new WithoutGroundLists(wfc), biomes,
                gradient)
            .GenerateTerrain(size);
    }

    private static HashSet<string> GroundOf(SimpleMapData map) => Cells(map.BackgroundLayer!).ToHashSet();

    private static string[] BiomesOn(SimpleMapData map) =>
        Cells(map.BiomeMap!).Distinct().OrderBy(id => id).ToArray();

    private static HashSet<string> ListOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToHashSet();

    private static IEnumerable<string> Cells(string[,] layer) => layer.Cast<string>();

    private static string[] Rows(string[,] layer) =>
        Enumerable.Range(0, layer.GetLength(0))
            .Select(y => string.Join(",", Enumerable.Range(0, layer.GetLength(1)).Select(x => layer[y, x])))
            .ToArray();

    /// <summary>The same solver, with the biome lists switched off in every solve it is asked for.</summary>
    private sealed class WithoutGroundLists(IWfcMapGenerator inner) : IWfcMapGenerator
    {
        public int MaxRetries
        {
            get => inner.MaxRetries;
            set => inner.MaxRetries = value;
        }

        public void SetSelectedVariants(Dictionary<string, string>? selectedVariants) =>
            inner.SetSelectedVariants(selectedVariants);

        public WfcGenerationResult GenerateMultiBiome(
            BiomeSet biomes,
            Func<Vector2I, BiomeDefinition> getBiomeAt,
            Vector2I size,
            ulong seed,
            IBiomeStrengthField? strengths = null,
            Func<string, bool>? tileFilter = null,
            bool groundFromBiomeLists = false,
            CancellationToken cancellationToken = default) =>
            inner.GenerateMultiBiome(biomes, getBiomeAt, size, seed, strengths, tileFilter, false, cancellationToken);
    }

    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
