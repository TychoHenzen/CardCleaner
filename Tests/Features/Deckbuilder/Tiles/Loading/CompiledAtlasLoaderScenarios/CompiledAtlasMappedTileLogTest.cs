using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading.CompiledAtlasLoaderScenarios;

/// <summary>
///     What the compiled atlas loader counts and logs for the tiles atlas_mapping names, those Godot refuses to
///     create included. Each refusal also prints Godot's own "Cannot create tile" error, which is expected here.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CompiledAtlasMappedTileLogTest : CompiledAtlasLoaderTestBase
{
    private const int SmallAtlasPixels = 64;

    [TestCase]
    public void AnEntryOutsideTheAtlasIsNotCounted()
    {
        var load = LoadSmallAtlas(OneEntryOutsideTheAtlas());

        AssertThat(load.CountLine).IsEqual(CountLine(created: 2, skipped: 0));
        AssertThat(load.Source.HasTile(new Vector2I(10, 0))).IsFalse();
    }

    [TestCase]
    public void AnEntryOutsideTheAtlasIsNamedInAWarning()
    {
        var load = LoadSmallAtlas(OneEntryOutsideTheAtlas());

        AssertThat(load.Problems.Count).IsEqual(1);
        AssertString(load.Problems[0])
            .StartsWith("warning:")
            .Contains("source \"1\"")
            .Contains("key \"9,0\"")
            .Contains("at (10, 0)")
            .Contains("size (1, 1)");
    }

    [TestCase]
    public void AnEntryOverlappingAnEarlierOneIsNotCountedAndIsNamedInAWarning()
    {
        var load = LoadSmallAtlas(Sources(
            ("3", "0,0", Square(0, 0, side: 2)),
            ("4", "7,5", Square(1, 1))));

        AssertThat(load.CountLine).IsEqual(CountLine(created: 1, skipped: 0));
        AssertThat(load.Problems.Count).IsEqual(1);
        AssertString(load.Problems[0])
            .StartsWith("warning:")
            .Contains("source \"4\"")
            .Contains("key \"7,5\"")
            .Contains("at (1, 1)")
            .Contains("size (1, 1)");
    }

    [TestCase]
    public void ANullRowIsSkippedAndNamedWithItsSourceAndKeyInAWarning()
    {
        var load = LoadSmallAtlas(Sources(
            ("1", "0,0", Square(0, 0)),
            ("1", "4,4", null!),
            ("2", "1,0", Square(1, 0))));

        AssertThat(load.CountLine).IsEqual(CountLine(created: 2, skipped: 0));
        AssertThat(load.Problems.Count).IsEqual(1);
        AssertString(load.Problems[0])
            .StartsWith("warning:")
            .Contains("source \"1\"")
            .Contains("key \"4,4\"")
            .Contains("null");
        AssertThat(load.Source.HasTile(new Vector2I(1, 0))).IsTrue();
    }

    [TestCase]
    public void AnEntryWhoseTileAlreadyExistsIsSkippedWithoutAWarning()
    {
        var load = LoadSmallAtlas(Sources(("1", "0,0", Square(0, 0)), ("2", "0,0", Square(0, 0))));

        AssertThat(load.CountLine).IsEqual(CountLine(created: 1, skipped: 1));
        AssertThat(string.Join("\n", load.Problems)).IsEmpty();
    }

    [TestCase]
    public void TheCommittedMappingCreatesEveryTileItListsWithoutAWarning()
    {
        AssertThat(_mapping?.Sources).IsNotNull();
        var rects = _mapping!.Sources!.Values.SelectMany(entries => entries.Values).ToList();
        var tiles = rects.Select(rect => new Vector2I(rect.X, rect.Y)).Distinct().Count();
        // A copy under its own path, because the default mapping's tile set is built once and then cached.
        var copyPath = CreateTemporaryPath(".json");
        AssertThat(DirAccess.CopyAbsolute(AtlasMappingPath, copyPath)).IsEqual(Error.Ok);

        var load = Load(copyPath);

        AssertThat(tiles).IsGreater(0);
        AssertThat(load.CountLine).IsEqual(CountLine(created: tiles, skipped: rects.Count - tiles));
        AssertThat(string.Join("\n", load.Problems)).IsEmpty();
    }

    // Tiles at (0, 0) and (1, 0), and one at (10, 0) in an atlas that is 4 tiles wide.
    private static Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>> OneEntryOutsideTheAtlas() =>
        Sources(("1", "0,0", Square(0, 0)), ("1", "1,0", Square(1, 0)), ("1", "9,0", Square(10, 0)));

    private static Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>> Sources(
        params (string Source, string Key, AtlasMapping.TileAtlasRect Rect)[] entries) =>
        entries.GroupBy(entry => entry.Source)
            .ToDictionary(group => group.Key, group => group.ToDictionary(entry => entry.Key, entry => entry.Rect));

    private static AtlasMapping.TileAtlasRect Square(int x, int y, int side = 1)
    {
        return new AtlasMapping.TileAtlasRect { X = x, Y = y, W = side, H = side };
    }

    private static string CountLine(int created, int skipped) =>
        $"message:[CompiledAtlasLoader] Created {created} tiles from atlas_mapping, skipped {skipped} existing";

    private LoadedAtlas LoadSmallAtlas(Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>> sources)
    {
        var mappingPath = CreateTemporaryPath(".json");
        var atlasPath = CreateTemporaryPath(".png");
        var atlas = new AtlasMapping.AtlasInfo
        {
            Path = atlasPath, Width = SmallAtlasPixels, Height = SmallAtlasPixels, TileSize = 16
        };
        WriteMapping(mappingPath, atlas, sources);
        var image = Image.CreateEmpty(SmallAtlasPixels, SmallAtlasPixels, false, Image.Format.Rgba8);
        AssertThat(image.SavePng(ProjectSettings.GlobalizePath(atlasPath))).IsEqual(Error.Ok);
        return Load(mappingPath);
    }

    private static LoadedAtlas Load(string mappingPath)
    {
        var log = new RecordingLog();
        var previousSink = ILog.Sink;
        TileSet? tileSet;
        try
        {
            ILog.Sink = log;
            tileSet = CompiledAtlasLoader.LoadCompiledTileSet(mappingPath);
        }
        finally
        {
            ILog.Sink = previousSink;
        }

        AssertThat(tileSet).IsNotNull();
        var countLine = log.Calls.Single(call => call.Contains("tiles from atlas_mapping"));
        var problems = log.Calls.Where(call => !call.StartsWith("message:", StringComparison.Ordinal)).ToList();
        return new LoadedAtlas(
            (TileSetAtlasSource)tileSet!.GetSource(CompiledAtlasTiles.SourceId), countLine, problems);
    }

    // Problems holds every warning and error line of the load.
    private sealed record LoadedAtlas(TileSetAtlasSource Source, string CountLine, List<string> Problems);

    private sealed class RecordingLog : ILog
    {
        public List<string> Calls { get; } = new();

        public void LogMessage(string message) => Calls.Add($"message:{message}");

        public void LogWarning(string message) => Calls.Add($"warning:{message}");

        public void LogError(string message) => Calls.Add($"error:{message}");

        public void LogError(string message, Exception exception) => Calls.Add($"error:{message}");
    }
}
