using System;
using System.Collections.Concurrent;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Mocks;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>The grid map pipeline's fallback start cell, its biome map and its biome distribution log.</summary>
[TestSuite]
public class GridMapGenerationPipelineTest
{
    private static readonly string[] BiomeIds = { "hills", "marsh", "dunes" };

    [TestCase]
    public static void AMapWithNoPassableCellGetsAPassableCenterInEveryLayer()
    {
        var size = new Vector2I(9, 7);
        var wfc = Substitute.For<IWfcMapGenerator>();
        wfc.GenerateMultiBiome(null!, null!, default, default)
            .ReturnsForAnyArgs(Solved(size, "cliff"), Solved(size, "lake"));
        var biomes = BiomeSet.From(new[] { Biome(0) });
        var provider = BiomeMaps.Create(biomes, (_, _) => Signature(0), size);
        var rng = RandomSources.Create(7);

        var map = GridTerrainPhase.CreatePipeline(rng, provider, Catalog(), wfc, biomes)
            .GeneratePopulated(size, rng);

        var center = new Vector2I(4, 3);
        AssertThat(map.PassableTiles.Count).IsEqual(1);
        AssertThat(map.PassableTiles[0]).IsEqual(center);
        AssertThat(map.PlayerStart).IsEqual(center);
        AssertThat(map.TileIds[3, 4]).IsEqual("sand");
        AssertThat(map.BackgroundLayer![3, 4]).IsEqual("sand");
        AssertThat(map.ForegroundLayer![3, 4]).IsEqual("");
        AssertThat(map.BackgroundLayer[0, 0]).IsEqual("cliff");
        AssertThat(map.ForegroundLayer[0, 0]).IsEqual("lake");
    }

    [TestCase]
    public static void TheBiomeMapHoldsTheBiomeOfEveryCell()
    {
        var size = new Vector2I(16, 12);
        var biomes = BiomeSet.From(new[] { Biome(0), Biome(1), Biome(2) });
        var provider = BiomeMaps.Create(biomes, (cell, _) => Signature(BandOf(cell)), size);

        var biomeMap = GridTerrainPhase.CreatePipeline(RandomSources.Create(4242), provider, Catalog())
            .GenerateTerrain(size).BiomeMap!;

        AssertThat(biomeMap.GetLength(0)).IsEqual(12);
        AssertThat(biomeMap.GetLength(1)).IsEqual(16);
        AssertThat(biomeMap[0, 0]).IsEqual("hills");
        AssertThat(biomeMap[11, 0]).IsEqual("marsh");
        AssertThat(biomeMap[3, 12]).IsEqual("dunes");
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            AssertThat(biomeMap[y, x]).IsEqual(BiomeIds[BandOf(new Vector2I(x, y))]);
    }

    [TestCase]
    public static void TheBiomeLogCountsEachCellOnceWhenTheMapUsesTheRandomFallback()
    {
        var size = new Vector2I(16, 12);
        var biomes = BiomeSet.From(new[] { Biome(0), Biome(1), Biome(2) });
        var provider = BiomeMaps.Create(biomes, (cell, _) => Signature(BandOf(cell)), size);
        // No WFC generator, so the pipeline fills the map with its random fallback.
        var pipeline = GridTerrainPhase.CreatePipeline(RandomSources.Create(4242), provider, Catalog());
        var log = Substitute.For<ILog>();
        var lines = new ConcurrentQueue<string>();
        log.When(sink => sink.LogMessage(Arg.Any<string>())).Do(call => lines.Enqueue(call.Arg<string>()));
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            pipeline.GenerateTerrain(size);
        }
        finally
        {
            ILog.Sink = previous;
        }

        // ASSUMPTION: ILog.Sink is process-wide, so only lines that name this suite's biomes are kept.
        var shares = lines.Where(line => BiomeIds.Any(id => line.StartsWith($"  {id}:", StringComparison.Ordinal)));
        // Bands of BandOf: 40 cells of hills, 80 of marsh and 72 of dunes, 192 in all.
        AssertThat(shares).ContainsExactlyInAnyOrder(
            Share("hills", 40, 40f * 100 / 192),
            Share("marsh", 80, 80f * 100 / 192),
            Share("dunes", 72, 72f * 100 / 192));
    }

    private static string Share(string biomeId, int cells, float percentage) =>
        $"  {biomeId}: {cells} tiles ({percentage:F1}%)";

    private static CardSignature Signature(int element)
    {
        var elements = new float[8];
        elements[element] = 1f;
        return new CardSignature(elements);
    }

    private static BiomeDefinition Biome(int element) =>
        new(BiomeIds[element], Signature(element), TilePool.Empty, TilePool.Empty);

    private static int BandOf(Vector2I cell) => cell.X >= 10 ? 2 : cell.Y < 4 ? 0 : 1;

    private static TileCatalogData Catalog()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition("sand", "Sand", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition("cliff", "Cliff", TilePassability.Solid, Vector2I.Zero));
        var autoTile = new TileDefinitionOptions { AutoTileVariants = new Vector2I?[16] };
        registry.RegisterTile(new TileDefinition("lake", "Lake", TilePassability.Solid, Vector2I.Zero, autoTile));
        return registry.ToCatalogData();
    }

    private static WfcGenerationResult Solved(Vector2I size, string tileId)
    {
        var tiles = new string[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            tiles[y, x] = tileId;
        return WfcGenerationResult.Succeeded(size, tiles, new string[size.Y, size.X], 1);
    }
}
