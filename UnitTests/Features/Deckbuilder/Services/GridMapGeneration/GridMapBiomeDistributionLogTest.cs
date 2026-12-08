using System;
using System.Collections.Concurrent;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.Mocks;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>The grid map pipeline's biome distribution log (#568).</summary>
[TestSuite]
public class GridMapBiomeDistributionLogTest
{
    private static readonly CardSignature West = new(new[] { 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f });
    private static readonly CardSignature East = new(new[] { 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f });

    [TestCase]
    public static void EachCellIsCountedOnceWhenTheMapUsesTheRandomFallback()
    {
        var size = new Vector2I(16, 12);
        var biomes = BiomeSet.From(new[] { Biome("logged_west", West), Biome("logged_east", East) });
        var provider = BiomeMaps.Create(biomes, (cell, _) => cell.X < 10 ? West : East, size);
        // No WFC generator, so the pipeline fills the map with its random fallback.
        var pipeline = GridTerrainPhase.CreatePipeline(
            RandomSources.Create(4242), provider, new MockTileRegistry().ToCatalogData());

        var lines = LinesLoggedBy(() => pipeline.GenerateTerrain(size));

        // ASSUMPTION: ILog.Sink is process-wide, so only lines that name this suite's biomes are kept.
        AssertThat(lines.Where(line => line.StartsWith("  logged_", StringComparison.Ordinal)))
            .ContainsExactlyInAnyOrder(
                $"  logged_west: 120 tiles ({62.5f:F1}%)",
                $"  logged_east: 72 tiles ({37.5f:F1}%)");
    }

    private static BiomeDefinition Biome(string id, CardSignature signature) =>
        new(id, signature, TilePool.Empty, TilePool.Empty);

    private static string[] LinesLoggedBy(Action act)
    {
        var lines = new ConcurrentQueue<string>();
        var log = Substitute.For<ILog>();
        log.When(sink => sink.LogMessage(Arg.Any<string>())).Do(call => lines.Enqueue(call.Arg<string>()));
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            act();
        }
        finally
        {
            ILog.Sink = previous;
        }

        return lines.ToArray();
    }
}
