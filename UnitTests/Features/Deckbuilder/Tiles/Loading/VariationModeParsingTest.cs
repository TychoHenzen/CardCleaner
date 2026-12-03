using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.TilesetLoading;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Pins how both tile loaders read a tile's variation mode: tiles.json through TileDataLoader, Tiled tilesets through
/// ParseHelpers. A known name loads as before and logs nothing; any other name loads as PerInstance and logs one
/// warning that names the tile and the value.
/// </summary>
[TestSuite]
public class VariationModeParsingTest
{
    private const string TilesJsonPath = "res://Data/Tiles/tiles.json";

    private const string Modes = "PerInstance,PerInstance,PerInstance,PerInstance," +
                                 "PerGeneration,PerGeneration,PerGeneration,PerInstance,PerInstance";

    // Seven known names (null leaves the field out, and the Tiled builder then passes its default "perinstance"), then
    // "contextual", whose selector was removed in January 2026, and a typo.
    private static readonly string?[] Names =
    {
        null, "", "perinstance", "per_instance", "pergeneration", "per_generation", "PerGeneration", "contextual",
        "per-generation"
    };

    [TestCase]
    public static void TilesJsonKeepsKnownModesAndWarnsOncePerUnknownMode()
    {
        var loaded = Capture("vm_json_", () => LoadTilesJson("vm_json_", Names));

        AssertThat(string.Join(",", loaded.Value)).IsEqual(Modes);
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(ExpectedWarnings("vm_json_"));
    }

    [TestCase]
    public static void TiledKeepsKnownModesAndWarnsOncePerUnknownMode()
    {
        var parsed = Capture("vm_tiled_", () => Names
            .Select((name, i) => ParseHelpers.ParseVariationMode(name ?? "perinstance", "vm_tiled_" + i))
            .ToArray());

        AssertThat(string.Join(",", parsed.Value)).IsEqual(Modes);
        AssertThat(string.Join("|", parsed.Warnings)).IsEqual(ExpectedWarnings("vm_tiled_"));
    }

    private static string ExpectedWarnings(string idPrefix) =>
        $"Tile '{idPrefix}7' has unknown variationMode 'contextual'; it loads as perinstance|" +
        $"Tile '{idPrefix}8' has unknown variationMode 'per-generation'; it loads as perinstance";

    // One tile per name, with ids idPrefix0, idPrefix1 and so on; returns their modes in the same order.
    private static VariationMode[] LoadTilesJson(string idPrefix, string?[] names)
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var tiles = names.Select((name, i) => Tile(idPrefix + i, name));
            var dataDir = Path.Combine(root, "Data", "Tiles");
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(Path.Combine(dataDir, "tiles.json"), "{\"tiles\":[" + string.Join(",", tiles) + "]}");
            var modes = TileDataLoader.LoadTileRegistry(new TempAssetPaths(root), TilesJsonPath).Tiles
                .ToDictionary(tile => tile.Id, tile => tile.VariationMode);
            return names.Select((_, i) => modes[idPrefix + i]).ToArray();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private static string Tile(string id, string? mode)
    {
        var modeField = mode == null ? "" : $",\"variationMode\":\"{mode}\"";
        return $"{{\"id\":\"{id}\",\"name\":\"{id}\"{modeField}}}";
    }

    // ASSUMPTION: ILog.Sink is process-wide, so a suite running at the same time may log into this recorder; only
    // warnings that name a tile id starting with idPrefix, which no other suite uses, are kept.
    private static Captured<T> Capture<T>(string idPrefix, Func<T> act)
    {
        var previous = ILog.Sink;
        var log = new RecordingLog();
        ILog.Sink = log;
        try
        {
            var value = act();
            var ownWarnings = log.Warnings
                .Where(line => line.Contains("'" + idPrefix, StringComparison.Ordinal))
                .ToArray();
            return new Captured<T>(value, ownWarnings);
        }
        finally
        {
            ILog.Sink = previous;
        }
    }

    private sealed record Captured<T>(T Value, string[] Warnings);

    private sealed class RecordingLog : ILog
    {
        private const string WarningTag = "warning:";
        private readonly ConcurrentQueue<string> _lines = new();

        public string[] Warnings => _lines
            .Where(line => line.StartsWith(WarningTag, StringComparison.Ordinal))
            .Select(line => line[WarningTag.Length..])
            .ToArray();

        public void LogMessage(string message) => _lines.Enqueue($"message:{message}");

        public void LogWarning(string message) => _lines.Enqueue(WarningTag + message);

        public void LogError(string message) => _lines.Enqueue($"error:{message}");

        public void LogError(string message, Exception exception) => _lines.Enqueue($"error:{message}");
    }
}
