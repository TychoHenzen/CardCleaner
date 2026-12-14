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
/// list of the biome each cell falls in, and the top layer draws no auto-tile that is missing from that biome's
/// foreground list (#710). The maps are made from the tile data the game ships: the Tiled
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

    // A seed whose plains map the walls of dark grass split, so the join has cells to open.
    private const ulong OpenedSeed = 2;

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

        // The top layer covers part of the ground, so it keeps to the biome too: grass on plains, sand on desert.
        var plainsTop = TopOf(plainsMap);
        var desertTop = TopOf(desertMap);
        AssertThat(plainsTop.Except(ForegroundListOf("plains")).ToArray()).IsEmpty();
        AssertThat(desertTop.Except(ForegroundListOf("desert")).ToArray()).IsEmpty();
        AssertThat(plainsTop.Count).IsGreater(0);
        AssertThat(desertTop.Count).IsGreater(0);
        AssertThat(plainsTop.Intersect(desertTop).ToArray()).IsEmpty();

        // The merged map, which the player walks on, holds nothing but those two layers' tiles.
        var plainsAll = ListOf("plains").Union(ForegroundListOf("plains"));
        var desertAll = ListOf("desert").Union(ForegroundListOf("desert"));
        AssertThat(Cells(plainsMap.TileIds).Except(plainsAll).ToArray()).IsEmpty();
        AssertThat(Cells(desertMap.TileIds).Except(desertAll).ToArray()).IsEmpty();
    }

    [TestCase(Timeout = 120000)]
    public static void AMapThatTheJoinOpensTakesEachOpenedCellFromItsOwnBiomesGrounds()
    {
        var solves = new RecordedSolves(BuildGenerator(TiledCatalog.Value));

        var map = GenerateMap(TiledCatalog.Value, Size, "plains", seed: OpenedSeed, generator: solves);

        var opened = OpenedCells(map, solves);
        AssertThat(opened.Count).IsGreater(0);
        foreach (var cell in opened)
        {
            var tile = map.TileIds[cell.Y, cell.X];
            AssertThat(ListOf(map.BiomeMap![cell.Y, cell.X]).Contains(tile)).IsTrue();
            AssertThat(map.BackgroundLayer![cell.Y, cell.X]).IsEqual(tile);
            AssertThat(map.ForegroundLayer![cell.Y, cell.X]).IsEqual(string.Empty);
        }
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
        var withoutLists = GenerateMap(catalog, small, "plains", withLists: false);

        AssertThat(map.Size).IsEqual(small);
        AssertThat(Cells(map.BackgroundLayer!).All(id => catalog.GetTile(id) != null)).IsTrue();
        AssertThat(Rows(map.BackgroundLayer!)).IsEqual(Rows(withoutLists.BackgroundLayer!));
        AssertThat(Rows(map.ForegroundLayer!)).IsEqual(Rows(withoutLists.ForegroundLayer!));
    }

    /// <summary>
    /// Builds the grid map the way GridTerrainPhase builds it, with every cell in <paramref name="biomeId"/>. With
    /// <paramref name="withLists"/> false, every biome's passable and foreground lists are empty, so no list steers
    /// either layer.
    /// </summary>
    private static SimpleMapData GenerateMap(
        TileCatalogData catalog, Vector2I size, string biomeId, bool withLists = true, ulong seed = Seed,
        IWfcMapGenerator? generator = null)
    {
        var biomes = withLists ? Biomes.Value : WithEmptyLists(Biomes.Value);
        var rng = RandomSources.Create(seed);
        var gradient = new ConstantBiomeGradient(biomes.Get(biomeId)!.AffinitySignature);
        var biomeProvider = BiomeMaps.Create(
            biomes, gradient.GetSignatureAt, size, catalog.GetDefaultPassableTileId(), catalog.GetDefaultSolidTileId());
        var wfc = generator ?? BuildGenerator(catalog);

        return GridTerrainPhase.CreatePipeline(rng, biomeProvider, catalog, wfc, biomes, gradient)
            .GenerateTerrain(size);
    }

    private static IWfcMapGenerator BuildGenerator(TileCatalogData catalog) =>
        WfcMapGenerator.Factory.Build(CompiledTransitionPairs.Load().Pairs, catalog);

    /// <summary>
    /// The cells whose merged tile is not the one the two solves' layers merge to: the cells the join opened.
    /// </summary>
    private static List<Vector2I> OpenedCells(SimpleMapData map, RecordedSolves solves)
    {
        var ground = solves.Layers[0];
        var top = solves.Layers[1];
        var opened = new List<Vector2I>();
        for (var y = 0; y < map.Size.Y; y++)
        for (var x = 0; x < map.Size.X; x++)
        {
            var drawn = TiledCatalog.Value.GetTile(top[y, x])?.HasAutoTileVariants == true ? top[y, x] : ground[y, x];
            if (map.TileIds[y, x] != drawn)
                opened.Add(new Vector2I(x, y));
        }

        return opened;
    }

    private static BiomeSet WithEmptyLists(BiomeSet biomes) =>
        BiomeSet.From(biomes.Biomes.Select(biome =>
            biome with { PassableTiles = TilePool.Empty, ForegroundTiles = new HashSet<string>() }));

    private static HashSet<string> TopOf(SimpleMapData map) =>
        Cells(map.ForegroundLayer!).Where(id => id.Length > 0).ToHashSet();

    private static HashSet<string> ForegroundListOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.ForegroundTiles.ToHashSet();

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

    /// <summary>Runs each solve on the real generator and keeps a copy of the layer it drew.</summary>
    private sealed class RecordedSolves(IWfcMapGenerator inner) : IWfcMapGenerator
    {
        public List<string[,]> Layers { get; } = new();

        public int MaxRetries
        {
            get => inner.MaxRetries;
            set => inner.MaxRetries = value;
        }

        public bool EnableConnectivity
        {
            get => inner.EnableConnectivity;
            set => inner.EnableConnectivity = value;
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
            BiomeListLayer biomeLists = BiomeListLayer.None,
            CancellationToken cancellationToken = default)
        {
            var result = inner.GenerateMultiBiome(
                biomes, getBiomeAt, size, seed, strengths, tileFilter, biomeLists, cancellationToken);
            Layers.Add((string[,])result.TileIds!.Clone());
            return result;
        }
    }

    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
