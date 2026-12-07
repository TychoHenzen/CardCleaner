using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Loads a tile file written into a temporary project root, and records the warnings that a load logs.
/// </summary>
internal static class TileFileLoading
{
    public static TileRegistryResult LoadFromTempRoot(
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

    /// <summary>Picks the warnings about tiles whose id starts with <paramref name="idPrefix"/>.</summary>
    public static Func<string, bool> AboutTiles(string idPrefix) =>
        line => line.Contains("'" + idPrefix, StringComparison.Ordinal);

    // ASSUMPTION: ILog.Sink is process-wide, so a suite running at the same time may log into this recorder; the
    // caller keeps only the warnings that no other suite logs.
    public static Captured<T> Capture<T>(Func<string, bool> isOwnWarning, Func<T> act)
    {
        var previous = ILog.Sink;
        var log = new RecordingLog();
        ILog.Sink = log;
        try
        {
            var value = act();
            return new Captured<T>(value, log.Warnings.Where(isOwnWarning).ToArray());
        }
        finally
        {
            ILog.Sink = previous;
        }
    }

    internal sealed record Captured<T>(T Value, string[] Warnings);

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
