using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Pins how both tile loaders read a tile's variation mode, each from a file it loads: tiles.json and a Tiled tileset.
/// A known name loads as before and logs nothing; any other name loads as PerInstance and logs one warning that names
/// the tile and the value.
/// </summary>
[TestSuite]
public class VariationModeParsingTest
{
    private const string TilesJsonPath = "res://Data/Tiles/tiles.json";
    private const string TsxPath = "res://modes.tsx";

    private const string Modes = "PerInstance,PerInstance,PerInstance,PerInstance," +
                                 "PerGeneration,PerGeneration,PerGeneration,PerInstance,PerInstance";

    // Seven known names (null leaves the field out), then "contextual", whose selector was removed in January 2026,
    // and a typo.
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
        var loaded = Capture("vm_tiled_", () => LoadTsx("vm_tiled_", Names));

        AssertThat(string.Join(",", loaded.Value)).IsEqual(Modes);
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(ExpectedWarnings("vm_tiled_"));
    }

    private static string ExpectedWarnings(string idPrefix) =>
        $"Tile '{idPrefix}7' has unknown variationMode 'contextual'; it loads as perinstance|" +
        $"Tile '{idPrefix}8' has unknown variationMode 'per-generation'; it loads as perinstance";

    // One tile per name, with ids idPrefix0, idPrefix1 and so on; returns their modes in the same order.
    private static VariationMode[] LoadTilesJson(string idPrefix, string?[] names)
    {
        var tiles = names.Select((name, i) => JsonTile(idPrefix + i, name));
        var json = "{\"tiles\":[" + string.Join(",", tiles) + "]}";
        var registry = LoadFromTempRoot(TilesJsonPath, json,
            paths => TileDataLoader.LoadTileRegistry(paths, TilesJsonPath));
        return ModesById(registry, idPrefix, names.Length);
    }

    // The same tiles as LoadTilesJson, as typed Tiled tiles: a tile's type is its id.
    private static VariationMode[] LoadTsx(string idPrefix, string?[] names)
    {
        var tiles = names.Select((name, i) => TsxTile(i, idPrefix + i, name));
        var tsx = "<tileset>" + string.Concat(tiles) + "</tileset>";
        var registry = LoadFromTempRoot(TsxPath, tsx, paths => TileDataLoader.LoadFromTsx(paths, TsxPath));
        return ModesById(registry, idPrefix, names.Length);
    }

    private static TileRegistryResult LoadFromTempRoot(
        string resPath, string content, Func<IAssetPaths, TileRegistryResult> load)
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var paths = new TempAssetPaths(root);
            var file = paths.Globalize(resPath);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
            return load(paths);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private static VariationMode[] ModesById(TileRegistryResult registry, string idPrefix, int count)
    {
        var modes = registry.Tiles.ToDictionary(tile => tile.Id, tile => tile.VariationMode);
        return Enumerable.Range(0, count).Select(i => modes[idPrefix + i]).ToArray();
    }

    private static string JsonTile(string id, string? mode)
    {
        var modeField = mode == null ? "" : $",\"variationMode\":\"{mode}\"";
        return $"{{\"id\":\"{id}\",\"name\":\"{id}\"{modeField}}}";
    }

    private static string TsxTile(int index, string id, string? mode)
    {
        var property = mode == null ? "" : $"<property name=\"variationmode\" value=\"{mode}\"/>";
        return $"<tile id=\"{index}\" type=\"{id}\"><properties>{property}</properties></tile>";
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

    // Kept apart from the shared Tests/TestUtilities/RecordingLog: that one stores calls in plain lists, which are not
    // safe to write from two threads. ILog.Sink is process-wide, so another suite may log into this recorder while
    // Capture reads it, and a ConcurrentQueue takes those writes safely.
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
