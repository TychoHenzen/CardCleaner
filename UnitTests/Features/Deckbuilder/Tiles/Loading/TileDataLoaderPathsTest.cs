using System.IO;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Tests.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Tests that the tile loaders resolve res:// paths through the injected IAssetPaths: a fake project root with
/// no data, or with malformed data, gives a recoverable result instead of an exception. A root with no
/// Tiled map loads tiles.json when no path is given (#711).
/// </summary>
[TestSuite]
public class TileDataLoaderPathsTest
{
    private const string TilesJsonPath = "res://Data/Tiles/tiles.json";
    private const string TiledMapPath = "res://Data/Tiled/tileset.tmx";

    [TestCase]
    public static void TestEmptyRootGivesEmptyRegistryResult()
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var result = TileDataLoader.LoadTileRegistry(new TempAssetPaths(root), TilesJsonPath);

            AssertThat(result.Tiles).IsEmpty();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [TestCase]
    public static void TestMalformedJsonGivesFallbackResult()
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var dataDir = Path.Combine(root, "Data", "Tiles");
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(Path.Combine(dataDir, "tiles.json"), "{ not json");

            var result = TileDataLoader.LoadTileRegistry(new TempAssetPaths(root), TilesJsonPath);

            AssertThat(result.Tiles).IsEmpty();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [TestCase]
    public static void TestMissingTiledMapLoadsTilesJsonWhenNoPathIsGiven()
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var dataDir = Path.Combine(root, "Data", "Tiles");
            Directory.CreateDirectory(dataDir);
            File.Copy(ShippedTileData.Paths.Globalize(TilesJsonPath), Path.Combine(dataDir, "tiles.json"));
            var paths = new TempAssetPaths(root);

            var result = TileDataLoader.LoadTileRegistry(paths);

            var fromJson = TileDataLoader.LoadFromJson(paths, TilesJsonPath);
            AssertThat(File.Exists(paths.Globalize(TiledMapPath))).IsFalse();
            AssertThat(result.Tiles.Count).IsGreater(0);
            AssertThat(result.Tiles.Select(tile => tile.Id).ToArray())
                .IsEqual(fromJson.Tiles.Select(tile => tile.Id).ToArray());
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [TestCase]
    public static void TestMissingTmxGivesNullMap()
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var map = TileDataLoader.LoadTmxMap(new TempAssetPaths(root), TiledMapPath);

            AssertThat(map).IsNull();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [TestCase]
    public static void TestMalformedTmxGivesNullMap()
    {
        var root = TempAssetPaths.CreateTempRoot();
        try
        {
            var tmxPath = new TempAssetPaths(root).Globalize(TiledMapPath);
            Directory.CreateDirectory(Path.GetDirectoryName(tmxPath)!);
            File.WriteAllText(tmxPath, "this is not xml");

            var map = TileDataLoader.LoadTmxMap(new TempAssetPaths(root), TiledMapPath);

            AssertThat(map).IsNull();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
