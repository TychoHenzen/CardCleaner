using System;
using System.IO;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Pins how both tile loaders read a tile's passability and layer, each from a file it loads: tiles.json and a Tiled
/// tileset. A known or missing name logs nothing. Any other name, "partial" included, loads the default (passable,
/// terrain) and logs one warning per value that names the tile and the value.
/// </summary>
[TestSuite]
public class PassabilityAndLayerParsingTest
{
    private const string TilesJsonPath = "res://Data/Tiles/tiles.json";
    private const string TsxPath = "res://names.tsx";

    private const string KnownLoaded = "Passable/Terrain,Passable/Terrain,Passable/Terrain,Solid/Decoration," +
                                       "PartiallyPassable/Structure,Solid/Effects";

    // Passability and layer as a file writes them; null leaves the field out.
    private static readonly (string? Passability, string? Layer)[] KnownNames =
    {
        (null, null), ("", ""), ("passable", "terrain"), ("solid", "decoration"),
        ("partially_passable", "structure"), ("Solid", "EFFECTS")
    };

    [TestCase]
    public static void TilesJsonKeepsKnownNamesWithoutWarnings()
    {
        var tiles = KnownTiles("pl_json_");

        var loaded = TileFileLoading.Capture(TileFileLoading.AboutTiles("pl_json_"), () => LoadTilesJson(tiles));

        AssertThat(loaded.Value).IsEqual(KnownLoaded);
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual("");
    }

    [TestCase]
    public static void TiledKeepsKnownNamesWithoutWarnings()
    {
        var tiles = KnownTiles("pl_tiled_");

        var loaded = TileFileLoading.Capture(TileFileLoading.AboutTiles("pl_tiled_"), () => LoadTsx(tiles));

        AssertThat(loaded.Value).IsEqual(KnownLoaded);
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual("");
    }

    [TestCase]
    public static void TilesJsonMisspelledNamesLoadPassableTerrainAndWarnForEach()
    {
        var tile = new FileTile(0, "test_rock", "sold", "decor");

        var loaded = TileFileLoading.Capture(TileFileLoading.AboutTiles("test_rock"), () => LoadTilesJson(tile));

        AssertThat(loaded.Value).IsEqual("Passable/Terrain");
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(
            "Tile 'test_rock' has unknown passability 'sold'; it loads as passable|" +
            "Tile 'test_rock' has unknown layer 'decor'; it loads as terrain");
    }

    [TestCase]
    public static void TiledTileMisspelledNamesLoadPassableTerrainAndWarnForEach()
    {
        var tile = new FileTile(7, "pl_edited", "sold", "decor");

        var loaded = TileFileLoading.Capture(TileFileLoading.AboutTiles("pl_edited"), () => LoadTsx(tile));

        AssertThat(loaded.Value).IsEqual("Passable/Terrain");
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(
            "Tile 'pl_edited' (Tiled tile 7) has unknown passability 'sold'; it loads as passable|" +
            "Tile 'pl_edited' (Tiled tile 7) has unknown layer 'decor'; it loads as terrain");
    }

    [TestCase]
    public static void TiledWangSetMisspelledNamesWarnNamingTheSetAndItsTile()
    {
        const string tsx = "<tileset><wangsets><wangset name=\"Mud\" class=\"PlWang\" type=\"corner\">" +
                           "<properties><property name=\"passability\" value=\"sold\"/>" +
                           "<property name=\"layer\" value=\"decor\"/></properties>" +
                           "<wangtile tileid=\"7\" wangid=\"0,1,0,1,0,1,0,1\"/></wangset></wangsets></tileset>";

        var loaded = TileFileLoading.Capture(
            TileFileLoading.AboutTiles("pl_wang"), () => Describe(LoadTsxText(tsx), "pl_wang"));

        AssertThat(loaded.Value).IsEqual("Passable/Terrain");
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(
            "Tile 'pl_wang' (Wang set 'PlWang', Tiled tile 7) has unknown passability 'sold'; it loads as passable|" +
            "Tile 'pl_wang' (Wang set 'PlWang', Tiled tile 7) has unknown layer 'decor'; it loads as terrain");
    }

    [TestCase]
    public static void PartialIsAnUnknownNameInBothFiles()
    {
        var listed = new FileTile(0, "pl_partial_json", "partial", null);
        var tiled = new FileTile(3, "pl_partial_tiled", "partial", null);

        var loaded = TileFileLoading.Capture(
            TileFileLoading.AboutTiles("pl_partial_"), () => LoadTilesJson(listed) + "," + LoadTsx(tiled));

        AssertThat(loaded.Value).IsEqual("Passable/Terrain,Passable/Terrain");
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual(
            "Tile 'pl_partial_json' has unknown passability 'partial'; it loads as passable|" +
            "Tile 'pl_partial_tiled' (Tiled tile 3) has unknown passability 'partial'; it loads as passable");
    }

    [TestCase]
    public static void ShippedTileFilesLogNoPassabilityOrLayerWarning()
    {
        var root = RepositoryRoot();
        var paths = new TempAssetPaths(root);
        var tilesets = Directory.GetFiles(Path.Combine(root, "Data", "Tiled"), "*.tsx");

        var loaded = TileFileLoading.Capture(
            line => line.Contains("passability", StringComparison.Ordinal)
                    || line.Contains("layer", StringComparison.Ordinal),
            () => tilesets.Select(file => TileDataLoader.LoadFromTsx(paths, file))
                .Append(TileDataLoader.LoadFromJson(paths))
                .Select(registry => registry.Tiles.Count)
                .ToArray());

        AssertThat(tilesets.Length).IsGreater(0);
        AssertThat(loaded.Value.All(count => count > 0)).IsTrue();
        AssertThat(string.Join("|", loaded.Warnings)).IsEqual("");
    }

    private static FileTile[] KnownTiles(string idPrefix) =>
        KnownNames.Select((name, i) => new FileTile(i, idPrefix + i, name.Passability, name.Layer)).ToArray();

    // Loads the tiles from a tiles.json file; returns "Passability/Layer" of each, in the same order.
    private static string LoadTilesJson(params FileTile[] tiles)
    {
        var json = "{\"tiles\":[" + string.Join(",", tiles.Select(JsonTile)) + "]}";
        var registry = TileFileLoading.LoadFromTempRoot(
            TilesJsonPath, json, paths => TileDataLoader.LoadTileRegistry(paths, TilesJsonPath));
        return Describe(registry, tiles.Select(tile => tile.Id).ToArray());
    }

    // The same tiles as typed Tiled tiles: a tile's type is its id, and its number is the Tiled tile number.
    private static string LoadTsx(params FileTile[] tiles)
    {
        var tsx = "<tileset>" + string.Concat(tiles.Select(TsxTile)) + "</tileset>";
        return Describe(LoadTsxText(tsx), tiles.Select(tile => tile.Id).ToArray());
    }

    private static TileRegistryResult LoadTsxText(string tsx) =>
        TileFileLoading.LoadFromTempRoot(TsxPath, tsx, paths => TileDataLoader.LoadFromTsx(paths, TsxPath));

    private static string Describe(TileRegistryResult registry, params string[] ids)
    {
        var tiles = registry.Tiles.ToDictionary(tile => tile.Id);
        return string.Join(",", ids.Select(id => $"{tiles[id].Passability}/{tiles[id].Layer}"));
    }

    private static string JsonTile(FileTile tile)
    {
        var passability = tile.Passability == null ? "" : $",\"passability\":\"{tile.Passability}\"";
        var layer = tile.Layer == null ? "" : $",\"layer\":\"{tile.Layer}\"";
        return $"{{\"id\":\"{tile.Id}\",\"name\":\"{tile.Id}\"{passability}{layer}}}";
    }

    private static string TsxTile(FileTile tile)
    {
        var passability = TsxProperty("passability", tile.Passability);
        var layer = TsxProperty("layer", tile.Layer);
        return $"<tile id=\"{tile.Number}\" type=\"{tile.Id}\"><properties>{passability}{layer}</properties></tile>";
    }

    private static string TsxProperty(string name, string? value) =>
        value == null ? "" : $"<property name=\"{name}\" value=\"{value}\"/>";

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "project.godot")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("No project.godot above the test binaries");
    }

    private sealed record FileTile(int Number, string Id, string? Passability, string? Layer);
}
