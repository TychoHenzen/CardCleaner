using System.IO;
using System.Linq;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// No tile set lists a tile outside its texture. A whole-game export loads every tile set to convert it to binary,
/// so the 5,973 such tiles of one source in ByPack/32x.tres printed 17,919 errors and kept the export busy for
/// minutes (issue 523). <see cref="TileSetAtlasBounds" /> reads the files; the fixture cases pin its rules.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TileSetAtlasBoundsTest
{
    // The tile set the game itself loads (Data/Tiles/tiles.json), so a scan that reads no tile set cannot pass.
    private const string GameTileSet = "Assets/Terrain/TileSets/ByPack/FantasyDreamland.tres";

    private const string FixtureHeader = "[gd_resource type=\"TileSet\" format=3]\n\n"
        + "[ext_resource type=\"Texture2D\" uid=\"uid://t\" path=\"res://T/sheet.png\" id=\"1_tex\"]\n\n"
        + "[sub_resource type=\"TileSetAtlasSource\" id=\"TileSetAtlasSource_a\"]\n"
        + "texture = ExtResource(\"1_tex\")\n";

    [TestCase]
    public static void NoTileSetListsATileOutsideItsTexture()
    {
        var problems = TileSetAtlasBounds.TileSetFiles().SelectMany(path => TileSetAtlasBounds.Problems(
            SourceScan.RelativePath(path), File.ReadAllText(path), TileSetAtlasBounds.ProjectTextureSize));

        // Joined into one string so a failure names every source with its file, texture, grid and first tile.
        AssertThat(string.Join(System.Environment.NewLine, problems)).IsEmpty();
    }

    [TestCase]
    public static void TheScanReadsTheTileSetTheGameLoads()
    {
        var files = TileSetAtlasBounds.TileSetFiles().Select(SourceScan.RelativePath).ToList();
        var text = File.ReadAllText(ProjectSettings.GlobalizePath("res://" + GameTileSet));

        AssertThat(files).Contains(GameTileSet);
        // With no texture size known every atlas source with tiles is reported, so a parser that finds none fails.
        AssertThat(TileSetAtlasBounds.Problems(GameTileSet, text, _ => null).Count()).IsGreater(0);
    }

    [TestCase]
    public static void TilesOutsideTheGridAreCountedAndTheFirstInFileOrderIsNamed()
    {
        const string text = FixtureHeader
            + "texture_region_size = Vector2i(32, 32)\n"
            + "48:72/0 = 0\n"
            + "50:2/0 = 0\n"
            + "0:73/0 = 0\n";

        var problems = TileSetAtlasBounds.Problems("Assets/X.tres", text, _ => new Vector2I(1568, 2336)).ToList();

        AssertThat(problems).ContainsExactly(
            "Assets/X.tres: TileSetAtlasSource_a (res://T/sheet.png, 1568 x 2336 px, 32 x 32 px tiles): "
            + "2 tiles outside its 49 x 73 grid, first at (50, 2)");
    }

    [TestCase]
    public static void TilesInsideTheGridPassAndTheRegionDefaultsToSixteenPixels()
    {
        const string text = FixtureHeader
            + "0:0/0 = 0\n"
            + "1:1/next_alternative_id = 2\n"
            + "1:1/0 = 0\n"
            + "\n[resource]\n"
            + "sources/0 = SubResource(\"TileSetAtlasSource_a\")\n";

        AssertThat(TileSetAtlasBounds.Problems("Assets/X.tres", text, _ => new Vector2I(32, 32)).ToList()).IsEmpty();
        AssertThat(TileSetAtlasBounds.Problems("Assets/X.tres", text, _ => new Vector2I(31, 32)).ToList())
            .ContainsExactly(
                "Assets/X.tres: TileSetAtlasSource_a (res://T/sheet.png, 31 x 32 px, 16 x 16 px tiles): "
                + "1 tiles outside its 1 x 2 grid, first at (1, 1)");
    }

    [TestCase]
    public static void MarginsAndSeparationShrinkTheGrid()
    {
        const string text = FixtureHeader
            + "margins = Vector2i(2, 2)\n"
            + "separation = Vector2i(2, 2)\n"
            + "1:0/0 = 0\n";

        // 34 px less a 2 px margin leaves 32 px: one 16 px region, and after a 2 px gap no room for a second one.
        AssertThat(TileSetAtlasBounds.Problems("Assets/X.tres", text, _ => new Vector2I(34, 34)).ToList())
            .ContainsExactly(
                "Assets/X.tres: TileSetAtlasSource_a (res://T/sheet.png, 34 x 34 px, 16 x 16 px tiles): "
                + "1 tiles outside its 1 x 1 grid, first at (1, 0)");
    }

    [TestCase]
    public static void AnUnknownTextureSizeOrAWideTileIsReported()
    {
        const string plain = FixtureHeader + "0:0/0 = 0\n";
        const string wide = plain + "3:4/size_in_atlas = Vector2i(2, 1)\n" + "3:4/0 = 0\n";

        AssertThat(TileSetAtlasBounds.Problems("Assets/X.tres", plain, _ => null).ToList()).ContainsExactly(
            "Assets/X.tres: TileSetAtlasSource_a: texture size unknown (res://T/sheet.png)");
        AssertThat(TileSetAtlasBounds.Problems("Assets/X.tres", wide, _ => new Vector2I(256, 256)).ToList())
            .ContainsExactly(
                "Assets/X.tres: TileSetAtlasSource_a: this check does not model 3:4/size_in_atlas; "
                + "extend TileSetAtlasBounds");
    }

    [TestCase]
    public static void ThePngHeaderGivesTheTextureSize()
    {
        var size = TileSetAtlasBounds.ProjectTextureSize("res://Assets/Graphics/Terrain/32/non-rm-a2-square.png");

        AssertThat(size?.ToString()).IsEqual("(1568, 2336)");
        AssertThat(TileSetAtlasBounds.PngSize("GIF89a, which is no PNG header"u8.ToArray()) == null).IsTrue();
    }
}
