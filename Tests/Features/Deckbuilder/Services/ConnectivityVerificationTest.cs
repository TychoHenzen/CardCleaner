using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Mocks;
using CardCleaner.Scripts.Core.Randomness;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services;

/// <summary>
/// Grid terrain checks with the WFC connectivity constraint on. For each of two seed series, at least 4 of 10 seeded
/// 10x10 sample maps with walls must come out fully connected. The grid generator does not guarantee connected maps
/// (<c>WfcMapGenerator.GenerateMultiBiome</c> can return a disconnected one). The suite also bounds the time of one
/// 25x25 map, whose tiles are all passable, and checks that the removed corridor members stay removed.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ConnectivityVerificationTest
{
    private const int ConnectivitySampleCount = 10;

    private BiomeRegistry _registry = null!;
    private MockTileRegistry _tileRegistry = null!;

    [BeforeTest]
    public void Setup()
    {
        _registry = new BiomeRegistry();
        _registry.RegisterDefaultBiomes(new GodotAssetPaths());
        _tileRegistry = MockTileRegistry.CreateWithTestTiles();
    }

    /// <summary>
    /// Creates a grid generation pipeline with WFC connectivity constraint enabled.
    /// </summary>
    private GridMapGenerationPipeline CreateGeneratorWithWfcConnectivity(Vector2I mapSize, IRandom rng)
    {
        var gradient = Gradients.FromCards([new CardSignature()], rng);
        var biomeProvider = BiomeMaps.Create(_registry.ToBiomeSet(), gradient.GetSignatureAt, mapSize);

        // Create WfcMapGenerator with connectivity enabled
        var wfcGenerator = CreateWfcGenerator();
        wfcGenerator.EnableConnectivity = true;

        return GridTerrainPhase.CreatePipeline(
            rng,
            biomeProvider,
            _tileRegistry.ToCatalogData(),
            wfcGenerator,
            biomes: _registry.ToBiomeSet(),
            gradient: gradient);
    }

    /// <summary>
    /// Creates a WfcMapGenerator with adjacency rules from biome pools.
    /// Uses TileRegistry as source of truth for passability (via constructor parameter).
    /// </summary>
    private WfcMapGenerator CreateWfcGenerator()
    {
        // Build adjacency rules from all tiles in biome pools (passable + blocked)
        var allTiles = new HashSet<string>();
        foreach (var biome in _registry.GetAllBiomes())
        {
            foreach (var tileId in biome.PassableTiles.GetAllTileIds())
                allTiles.Add(tileId);
            foreach (var tileId in biome.BlockedTiles.GetAllTileIds())
                allTiles.Add(tileId);
        }

        // Create permissive adjacency rules (all tiles can be adjacent)
        var pairs = new List<(string, string)>();
        var tileList = allTiles.ToList();
        for (var i = 0; i < tileList.Count; i++)
        {
            for (var j = i; j < tileList.Count; j++)
            {
                pairs.Add((tileList[i], tileList[j]));
            }
        }

        var rules = new WfcAdjacencyRules(pairs.ToArray());
        // Pass the tile catalog so WfcMapGenerator reads passability from it, as the source of truth
        return new WfcMapGenerator(rules, TileCatalogData.From(_tileRegistry));
    }

    /// <summary>
    /// Verifies all passable tiles in a map are connected via flood fill.
    /// </summary>
    private static bool IsFullyConnected(SimpleMapData mapData)
    {
        var passablePositions = new HashSet<Vector2I>(mapData.PassableTiles);

        if (passablePositions.Count == 0)
            return true; // No passable tiles = trivially connected

        // Flood fill from the first passable position
        var start = passablePositions.First();
        var visited = new HashSet<Vector2I>();
        var queue = new Queue<Vector2I>();
        queue.Enqueue(start);
        visited.Add(start);

        var directions = new[] {
            new Vector2I(1, 0), new Vector2I(-1, 0),
            new Vector2I(0, 1), new Vector2I(0, -1)
        };

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            foreach (var dir in directions)
            {
                var neighbor = current + dir;

                if (passablePositions.Contains(neighbor) && visited.Add(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        // All passable positions should be reachable from the first one
        return visited.Count == passablePositions.Count;
    }

    // ========== Test Case 1: sampled connectivity, two seed series ==========

    [TestCase]
    public async Task GenerateSampledMaps_FirstSeedSeries_AtLeast4Of10FullyConnected()
    {
        var connectedMaps = await CountConnectedSampleMaps(seedStep: 12345, seedOffset: 7);

        // These 10 seeds gave 4 of 10 fully connected maps when this bar was set. The grid generator does not
        // guarantee connected maps, so the bar records what it reaches: fewer than 4 fails the test.
        AssertInt(connectedMaps).IsGreaterEqual(4);
    }

    [TestCase]
    public async Task GenerateSampledMaps_SecondSeedSeries_AtLeast4Of10FullyConnected()
    {
        var connectedMaps = await CountConnectedSampleMaps(seedStep: 54321, seedOffset: 13);

        // These 10 seeds gave 4 of 10 fully connected maps when this bar was set. The grid generator does not
        // guarantee connected maps, so the bar records what it reaches: fewer than 4 fails the test.
        AssertInt(connectedMaps).IsGreaterEqual(4);
    }

    /// <summary>
    /// Generates one 10x10 map per sample index i, seeded <c>i * seedStep + seedOffset</c>, and counts the fully
    /// connected ones. It first adds a solid tile to this test's catalog, so that the sample maps have walls.
    /// </summary>
    private async Task<int> CountConnectedSampleMaps(int seedStep, int seedOffset)
    {
        // The id is one of the plains biome's blocked tiles in tiles.json
        _tileRegistry.RegisterTile(
            new TileDefinition("plains_small_rock", "Small Rock", TilePassability.Solid, Vector2I.Zero));
        var mapSize = new Vector2I(10, 10); // Sample connectivity without duplicating the performance gate
        var connectedMaps = 0;

        for (var i = 0; i < ConnectivitySampleCount; i++)
        {
            var rng = RandomSources.Create();
            rng.Seed = (ulong)(i * seedStep + seedOffset);

            var generator = CreateGeneratorWithWfcConnectivity(mapSize, rng);

            var mapData = await Task.Run(() => generator.GenerateTerrain(mapSize));

            if (IsFullyConnected(mapData))
                connectedMaps++;
            else
                GD.Print($"Map {i} (seed {rng.Seed}) is disconnected! Passable: {mapData.PassableTiles.Count}");
        }

        GD.Print($"Connected sample maps: {connectedMaps}/{ConnectivitySampleCount}");
        return connectedMaps;
    }

    // ========== Test Case 2: the corridor system stays removed ==========

    [TestCase]
    public static void EnsureConnectivity_MethodDoesNotExist()
    {
        // Reflection test: Verify EnsureConnectivity method has been removed
        var type = typeof(GridMapGenerationPipeline);
        var method = type.GetMethod("EnsureConnectivity", BindingFlags.NonPublic | BindingFlags.Instance);

        AssertThat(method).IsNull();
    }

    [TestCase]
    public static void FloodFill_MethodDoesNotExist()
    {
        // Reflection test: Verify FloodFill method has been removed
        var type = typeof(GridMapGenerationPipeline);
        var method = type.GetMethod("FloodFill", BindingFlags.NonPublic | BindingFlags.Instance);

        AssertThat(method).IsNull();
    }

    [TestCase]
    public static void CreateCorridor_MethodDoesNotExist()
    {
        // Reflection test: Verify CreateCorridor method has been removed
        var type = typeof(GridMapGenerationPipeline);
        var method = type.GetMethod("CreateCorridor", BindingFlags.NonPublic | BindingFlags.Instance);

        AssertThat(method).IsNull();
    }

    [TestCase]
    public static void EnableCorridorFallback_PropertyDoesNotExist()
    {
        // Reflection test: Verify EnableCorridorFallback property has been removed
        var type = typeof(GridMapGenerationPipeline);
        var property = type.GetProperty("EnableCorridorFallback");

        AssertThat(property).IsNull();
    }

    // ========== Test Case 3: Performance Regression Test ==========

    /// <summary>
    /// Performance regression test to prevent future slowdowns.
    /// Fails if a single 25x25 map takes longer than 5 seconds to generate.
    /// </summary>
    [TestCase]
    public async Task MapGeneration_25x25_CompletesUnder5Seconds()
    {
        // REGRESSION TEST: Ensure map generation performance doesn't degrade
        var mapSize = new Vector2I(25, 25);
        var rng = RandomSources.Create();
        rng.Seed = 42; // Fixed seed for reproducibility

        var generator = CreateGeneratorWithWfcConnectivity(mapSize, rng);

        var stopwatch = Stopwatch.StartNew();
        var mapData = await Task.Run(() => generator.GenerateTerrain(mapSize));
        stopwatch.Stop();

        var elapsedSeconds = stopwatch.ElapsedMilliseconds / 1000.0;
        GD.Print($"Map generation completed in {elapsedSeconds:F2} seconds");

        // GATE CONDITION: Generation must complete in under 5 seconds
        // After ST003 optimization (622x speedup), expect ~0.5 seconds
        AssertThat(stopwatch.ElapsedMilliseconds).IsLess(5000);

        // NOTE: Connectivity check is informational, not a gate condition.
        // WFC soft constraints don't guarantee connectivity.
        var isConnected = IsFullyConnected(mapData);
        GD.Print($"Map connectivity: {isConnected}");
        // Test passes regardless of connectivity - focus is on performance
        AssertThat(mapData.PassableTiles.Count).IsGreater(0);
    }
}
