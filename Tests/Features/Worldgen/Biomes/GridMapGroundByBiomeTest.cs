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
using NSubstitute;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The ground layer of a grid map, the bottom layer that bushes and mounds sit on, draws the tiles on the passable
/// list of the biome each cell falls in, and the top layer draws no auto-tile that is missing from that biome's
/// foreground list (#710 to #714). The maps are made from the tile data the game ships: the Tiled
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

    // The rock pile that the test draws into the top layer, as a wall from the top of the map to its bottom. A
    // natural map rarely splits, because each solve keeps its own layer in one piece, so the test builds the split.
    private const string WallTile = "rocks1";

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
    public static void AllForestAndAllMountainMapsDrawOnlyTheirOwnGroundsAndNoPlainOnes()
    {
        var forestMap = GenerateMap(TiledCatalog.Value, Size, "forest");
        var mountainMap = GenerateMap(TiledCatalog.Value, Size, "mountains");

        AssertThat(BiomesOn(forestMap)).IsEqual(new[] { "forest" });
        AssertThat(BiomesOn(mountainMap)).IsEqual(new[] { "mountains" });
        var forestGround = GroundOf(forestMap);
        var mountainGround = GroundOf(mountainMap);
        AssertThat(forestGround.Except(ListOf("forest")).ToArray()).IsEmpty();
        AssertThat(mountainGround.Except(ListOf("mountains")).ToArray()).IsEmpty();
        AssertThat(forestGround.Count).IsGreater(1);
        AssertThat(mountainGround.Count).IsGreater(1);
        AssertThat(forestGround.Intersect(mountainGround).ToArray()).IsEmpty();

        // The plain grass, dirt and sand every biome drew before #705 are the tiles named base_grass, base_dirt and
        // base_sand; the check would pass for nothing if the catalog held none of them.
        var plainGrounds = PlainGrounds();
        AssertThat(plainGrounds.Count).IsGreater(0);
        AssertThat(forestGround.Intersect(plainGrounds).ToArray()).IsEmpty();
        AssertThat(mountainGround.Intersect(plainGrounds).ToArray()).IsEmpty();

        // The top layer keeps to each biome's own list too, so no grass, dirt or sand patch lies on the grounds.
        AssertThat(TopOf(forestMap).Except(ForegroundListOf("forest")).ToArray()).IsEmpty();
        AssertThat(TopOf(mountainMap).Except(ForegroundListOf("mountains")).ToArray()).IsEmpty();
    }

    [TestCase(Timeout = 120000)]
    public static void AllTundraAndAllWaterMapsDrawOnlyTheirOwnGroundsAndNoPlainGrassDirtOrSand()
    {
        var tundraMap = GenerateMap(TiledCatalog.Value, Size, "tundra");
        var waterMap = GenerateMap(TiledCatalog.Value, Size, "water");

        var (tundraGround, tundraTop) = DrawnOnlyFromItsOwnLists(tundraMap, "tundra");
        var (waterGround, waterTop) = DrawnOnlyFromItsOwnLists(waterMap, "water");
        AssertThat(tundraGround.Intersect(waterGround).ToArray()).IsEmpty();
        AssertNoPlainGround(tundraGround.Union(waterGround));

        // Rocks lie on the snow, and sand banks (and rocks) in the water.
        AssertThat(tundraTop.Count).IsGreater(0);
        AssertThat(waterTop.Overlaps(new[] { "fdr_sand1", "fdr_sand2" })).IsTrue();
    }

    [TestCase(Timeout = 120000)]
    public static void AllCaveAndAllVolcanicMapsDrawOnlyTheirOwnGroundsAndNoPlainGrassDirtOrSand()
    {
        var caveMap = GenerateMap(TiledCatalog.Value, Size, "cave");
        var volcanicMap = GenerateMap(TiledCatalog.Value, Size, "volcanic");

        var (caveGround, _) = DrawnOnlyFromItsOwnLists(caveMap, "cave");
        var (volcanicGround, _) = DrawnOnlyFromItsOwnLists(volcanicMap, "volcanic");

        // Neither map shares a ground with the other, and none of the plain grounds every biome drew before each got
        // its own is on either.
        AssertThat(caveGround.Intersect(volcanicGround).ToArray()).IsEmpty();
        AssertNoPlainGround(caveGround.Union(volcanicGround));
    }

    [TestCase(Timeout = 120000)]
    public static void AllSwampAndAllMagicalMapsDrawOnlyTheirOwnGroundsAndNoPlainGrassDirtOrSand()
    {
        var swampMap = GenerateMap(TiledCatalog.Value, Size, "swamp");
        var magicalMap = GenerateMap(TiledCatalog.Value, Size, "magical");

        AssertThat(BiomesOn(swampMap)).IsEqual(new[] { "swamp" });
        AssertThat(BiomesOn(magicalMap)).IsEqual(new[] { "magical" });
        var swampGround = GroundOf(swampMap);
        var magicalGround = GroundOf(magicalMap);
        AssertThat(swampGround.Except(ListOf("swamp")).ToArray()).IsEmpty();
        AssertThat(magicalGround.Except(ListOf("magical")).ToArray()).IsEmpty();
        AssertThat(swampGround.Count).IsGreater(1);
        AssertThat(magicalGround.Count).IsGreater(1);
        AssertThat(swampGround.Intersect(magicalGround).ToArray()).IsEmpty();

        // None of them is a plain ground that every biome drew before #705, and neither list holds one.
        AssertThat(swampGround.Union(magicalGround).Where(IsPlainGround).ToArray()).IsEmpty();
        AssertThat(ListOf("swamp").Union(ListOf("magical")).Where(IsPlainGround).ToArray()).IsEmpty();

        // The top layer covers part of the ground, so it keeps to each biome's own short list too: with no list it
        // covered a third or more of the swamp and the enchanted ground with grass, sand and rocks.
        AssertThat(ForegroundListOf("swamp").Count).IsGreater(0);
        AssertThat(ForegroundListOf("magical").Count).IsGreater(0);
        AssertThat(TopOf(swampMap).Except(ForegroundListOf("swamp")).ToArray()).IsEmpty();
        AssertThat(TopOf(magicalMap).Except(ForegroundListOf("magical")).ToArray()).IsEmpty();

        // The merged map, which the player walks on, holds nothing but those two layers' tiles.
        var swampAll = ListOf("swamp").Union(ForegroundListOf("swamp"));
        var magicalAll = ListOf("magical").Union(ForegroundListOf("magical"));
        AssertThat(Cells(swampMap.TileIds).Except(swampAll).ToArray()).IsEmpty();
        AssertThat(Cells(magicalMap.TileIds).Except(magicalAll).ToArray()).IsEmpty();
    }

    [TestCase(Timeout = 120000)]
    public static void AMapThatTheJoinOpensTakesEachOpenedCellFromItsOwnBiomesGrounds()
    {
        var layers = new List<string[,]>();
        var solves = Recording(BuildGenerator(TiledCatalog.Value), layers, wallColumn: Size.X / 2);

        var map = GenerateMap(TiledCatalog.Value, Size, "plains", generator: solves);

        var opened = OpenedCells(map, ground: layers[0], top: layers[1]);
        AssertBool(TiledCatalog.Value.IsPassable(WallTile)).IsFalse();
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
    /// A generator that runs each solve on <paramref name="real"/> and adds a copy of the layer it drew to
    /// <paramref name="layers"/>: the ground first, then the top layer. With <paramref name="wallColumn"/>, the top
    /// layer first gets a wall of <see cref="WallTile"/> down that column, so the merged map splits in two.
    /// </summary>
    private static IWfcMapGenerator Recording(IWfcMapGenerator real, List<string[,]> layers, int? wallColumn = null)
    {
        var solves = Substitute.For<IWfcMapGenerator>();
        solves.EnableConnectivity = real.EnableConnectivity;
        solves.When(s => s.SetSelectedVariants(Arg.Any<Dictionary<string, string>?>()))
            .Do(call => real.SetSelectedVariants(call.Arg<Dictionary<string, string>?>()));
        solves.GenerateMultiBiome(null!, null!, default, default).ReturnsForAnyArgs(call =>
        {
            real.MaxRetries = solves.MaxRetries;
            var result = real.GenerateMultiBiome(
                call.ArgAt<BiomeSet>(0), call.ArgAt<Func<Vector2I, BiomeDefinition>>(1), call.ArgAt<Vector2I>(2),
                call.ArgAt<ulong>(3), call.ArgAt<IBiomeStrengthField?>(4), call.ArgAt<Func<string, bool>?>(5),
                (BiomeListLayer)call[6], call.ArgAt<CancellationToken>(7));
            if (wallColumn is { } column && layers.Count == 1)
            {
                for (var y = 0; y < result.TileIds!.GetLength(0); y++)
                    result.TileIds[y, column] = WallTile;
            }

            layers.Add((string[,])result.TileIds!.Clone());
            return result;
        });
        return solves;
    }

    /// <summary>
    /// The cells whose merged tile is not the one the two solves' layers merge to: the cells the join opened.
    /// </summary>
    private static List<Vector2I> OpenedCells(SimpleMapData map, string[,] ground, string[,] top)
    {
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

    /// <summary>
    /// Checks that a map made of <paramref name="biomeId"/> cells holds that biome only, that its ground layer uses two
    /// or more tiles of the biome's ground list and nothing else, that its top layer uses only the biome's foreground
    /// list, and that the merged map holds nothing but those two layers' tiles. Returns the two layers' tiles.
    /// </summary>
    private static DrawnTiles DrawnOnlyFromItsOwnLists(SimpleMapData map, string biomeId)
    {
        AssertThat(BiomesOn(map)).IsEqual(new[] { biomeId });
        var ground = GroundOf(map);
        var top = TopOf(map);
        AssertThat(ground.Except(ListOf(biomeId)).ToArray()).IsEmpty();
        AssertThat(ground.Count).IsGreater(1);
        AssertThat(top.Except(ForegroundListOf(biomeId)).ToArray()).IsEmpty();
        AssertThat(Cells(map.TileIds).Except(ground.Union(top)).ToArray()).IsEmpty();
        return new DrawnTiles(ground, top);
    }

    // The plain grounds are the ones every biome drew before each got its own; the check is empty without them.
    private static void AssertNoPlainGround(IEnumerable<string> grounds)
    {
        var plain = PlainGrounds();
        AssertThat(plain.Count).IsGreater(10);
        AssertThat(grounds.Intersect(plain).ToArray()).IsEmpty();
    }

    private static BiomeSet WithEmptyLists(BiomeSet biomes) =>
        BiomeSet.From(biomes.Biomes.Select(biome =>
            biome with { PassableTiles = TilePool.Empty, ForegroundTiles = new HashSet<string>() }));

    private static HashSet<string> TopOf(SimpleMapData map) =>
        Cells(map.ForegroundLayer!).Where(id => id.Length > 0).ToHashSet();

    // The grass, dirt and sand grounds of the tile set (base_grass1 to 12, base_dirt1 to 6, base_sand1 to 3).
    private static HashSet<string> PlainGrounds() => TiledCatalog.Value.TileIds.Where(IsPlainGround).ToHashSet();

    private static HashSet<string> ForegroundListOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.ForegroundTiles.ToHashSet();

    private static HashSet<string> GroundOf(SimpleMapData map) => Cells(map.BackgroundLayer!).ToHashSet();

    private static string[] BiomesOn(SimpleMapData map) =>
        Cells(map.BiomeMap!).Distinct().OrderBy(id => id).ToArray();

    private static HashSet<string> ListOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToHashSet();

    // The plain grass, dirt and sand grounds of the City sheet, which every biome drew before #705.
    private static bool IsPlainGround(string tileId) =>
        tileId.StartsWith("base_grass", StringComparison.Ordinal)
        || tileId.StartsWith("base_dirt", StringComparison.Ordinal)
        || tileId.StartsWith("base_sand", StringComparison.Ordinal);

    private static IEnumerable<string> Cells(string[,] layer) => layer.Cast<string>();

    private static string[] Rows(string[,] layer) =>
        Enumerable.Range(0, layer.GetLength(0))
            .Select(y => string.Join(",", Enumerable.Range(0, layer.GetLength(1)).Select(x => layer[y, x])))
            .ToArray();

    /// <summary>The tiles a map's ground layer and top layer draw.</summary>
    private sealed record DrawnTiles(HashSet<string> Ground, HashSet<string> Top);

    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
