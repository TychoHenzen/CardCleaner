using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.Features.Worldgen.Support;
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
        var log = new RecordingLog();

        var map = await GenerateLoggingTo(log);

        var cells = map.BiomeMap!.Cast<string>().GroupBy(id => id).Select(biome => $"{biome.Key} {biome.Count()}");
        var lines = log.Lines.Select(line => ShareLine.Match(line)).Where(match => match.Success).ToList();
        var shares = lines.Sum(
            match => double.Parse(match.Groups[3].Value.Replace(',', '.'), CultureInfo.InvariantCulture));
        AssertBool(log.Lines.Any(line => line.EndsWith("Biome distribution:", StringComparison.Ordinal))).IsTrue();
        AssertThat(Sorted(lines.Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}")))
            .IsEqual(Sorted(cells));
        AssertInt(lines.Sum(match => int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture))).IsEqual(192);
        // Each line rounds its share to one decimal, so it is off by at most 0.05.
        AssertBool(Math.Abs(shares - 100.0) <= 0.05 * lines.Count + 1e-9).IsTrue();
    }

    private static async Task<SimpleMapData> GenerateLoggingTo(ILog log)
    {
        var generator = GameGridMapGenerator.Create();
        var config = new MapGenerationConfig
        {
            Size = new Vector2I(16, 12), Seed = 4242, MapSeeds = MeshMapGeneratorFixture.TerrainCards()
        };
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            var generated = await generator.GenerateAsync(config);
            return (SimpleMapData)((SimpleGeneratedMap)generated).RawMapData;
        }
        finally
        {
            ILog.Sink = previous;
        }
    }

    private static string Sorted(IEnumerable<string> entries) =>
        string.Join(", ", entries.Order(StringComparer.Ordinal));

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
