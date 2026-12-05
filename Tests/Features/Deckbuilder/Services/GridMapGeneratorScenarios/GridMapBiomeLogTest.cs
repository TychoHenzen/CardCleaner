using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneratorScenarios;

/// <summary>The "Biome distribution" lines that a grid map generation writes to the log (#568).</summary>
[TestSuite]
[RequireGodotRuntime]
public class GridMapBiomeLogTest
{
    private static readonly Regex ShareLine = new(@"^\s+(\S+): (\d+) tiles \((\d+[.,]\d)%\)$");

    [TestCase(Timeout = 120000)]
    public static async Task TheBiomeLogCountsEveryCellOfTheFinishedMapOnce()
    {
        var size = new Vector2I(16, 12);
        var tiles = TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource()));
        var generator = MapPipeline.GeneratorFor(new GridTerrainPhase(
            tiles,
            MeshMapGeneratorFixture.DefaultBiomes(),
            CompiledTransitionPairs.Load(),
            new WfcMapGenerator.Factory()));
        var config = new MapGenerationConfig
        {
            Size = size, Seed = 4242, MapSeeds = MeshMapGeneratorFixture.TerrainCards()
        };
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        IGeneratedMap generated;
        try
        {
            generated = await generator.GenerateAsync(config);
        }
        finally
        {
            ILog.Sink = previous;
        }

        var map = (SimpleMapData)((SimpleGeneratedMap)generated).RawMapData;
        var cells = map.BiomeMap!.Cast<string>()
            .GroupBy(id => id)
            .ToDictionary(biome => biome.Key, biome => biome.Count());
        var lines = log.Lines.Select(line => ShareLine.Match(line)).Where(match => match.Success).ToList();
        var logged = lines.ToDictionary(
            match => match.Groups[1].Value,
            match => int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        var shares = lines.Sum(
            match => double.Parse(match.Groups[3].Value.Replace(',', '.'), CultureInfo.InvariantCulture));

        AssertBool(log.Lines.Any(line => line.EndsWith("Biome distribution:", StringComparison.Ordinal))).IsTrue();
        AssertThat(string.Join(", ", logged.OrderBy(biome => biome.Key, StringComparer.Ordinal)))
            .IsEqual(string.Join(", ", cells.OrderBy(biome => biome.Key, StringComparer.Ordinal)));
        AssertInt(logged.Values.Sum()).IsEqual(192);
        // Each line rounds its share to one decimal, so it is off by at most 0.05.
        AssertBool(Math.Abs(shares - 100.0) <= 0.05 * lines.Count + 1e-9).IsTrue();
    }

    private sealed class RecordingLog : ILog
    {
        private readonly ConcurrentQueue<string> _lines = new();

        public string[] Lines => _lines.ToArray();

        public void LogMessage(string message) => _lines.Enqueue(message);

        public void LogWarning(string message) => _lines.Enqueue(message);

        public void LogError(string message) => _lines.Enqueue(message);

        public void LogError(string message, Exception exception) => _lines.Enqueue(message);
    }
}
