#if TOOLS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// The compiled atlas mapping files each tileset's tiles under the source id the game's loader gives them (the
/// tileset's firstgid in the map), so <see cref="AtlasMapping.Translate" /> finds a tile by its own source id and sheet
/// coordinates, and two tilesets with a tile at the same coordinates keep both entries.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TmxAtlasMappingTest
{
    private const string CommittedMappingPath = "res://Data/CompiledAtlas/atlas_mapping.json";
    private const string CatalogMapPath = "res://Data/Tiled/tileset.tmx";

    private static readonly Color Red = new(1f, 0f, 0f);
    private static readonly Color Blue = new(0f, 0f, 1f);

    [TestCase]
    public void TwoTilesetsWithATileAtTheSameCoordinatesAreFoundByTheirOwnSourceId()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0, 3);
        var blue = scratch.AddTileset("blue", Blue, 0, 3);
        var map = scratch.AddMap((red, 1), (blue, 5));

        var output = scratch.Compile([red, blue], [map]);

        var mapping = AtlasMapping.Load(Path.Combine(output, "atlas_mapping.json"));
        var atlas = Image.LoadFromFile(Path.Combine(output, "terrain_atlas.png"));
        AssertThat(mapping).IsNotNull();
        foreach (var coordinates in new[] { new Vector2I(0, 0), new Vector2I(1, 1) })
        {
            // Both sheets have a tile here; the lookup by source id tells them apart.
            AssertString(ColourOfTile(1, coordinates, mapping, atlas)).IsEqual(Red.ToHtml());
            AssertString(ColourOfTile(5, coordinates, mapping, atlas)).IsEqual(Blue.ToHtml());
        }
    }

    [TestCase]
    public void TheMappingHoldsOneSourceForEachReferencedTilesetAndNoSourceOne()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0, 3);
        var blue = scratch.AddTileset("blue", Blue, 0, 3);
        var map = scratch.AddMap((red, 7), (blue, 5));

        var output = scratch.Compile([red, blue], [map]);

        var entryCounts = EntryCountsBySource(Path.Combine(output, "atlas_mapping.json"));
        AssertThat(entryCounts.Keys.Order().ToArray()).IsEqual(new[] { "5", "7" });
        AssertInt(entryCounts["5"]).IsEqual(2);
        AssertInt(entryCounts["7"]).IsEqual(2);
    }

    [TestCase]
    public void ATilesetNoMapReferencesIsPackedButHasNoMappingEntry()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0);
        var blue = scratch.AddTileset("blue", Blue, 0);
        var map = scratch.AddMap((red, 1));

        var output = scratch.Compile([red, blue], [map]);

        var entryCounts = EntryCountsBySource(Path.Combine(output, "atlas_mapping.json"));
        AssertThat(entryCounts.Keys.ToArray()).IsEqual(new[] { "1" });
        AssertInt(entryCounts["1"]).IsEqual(1);
        // The atlas still holds both tiles, in the order of the file names (blue.tsx, red.tsx): the picture does not
        // depend on which tilesets a map references.
        var atlas = Image.LoadFromFile(Path.Combine(output, "terrain_atlas.png"));
        AssertString(ColourAtCell(atlas, new Vector2I(0, 0))).IsEqual(Blue.ToHtml());
        AssertString(ColourAtCell(atlas, new Vector2I(1, 0))).IsEqual(Red.ToHtml());
    }

    [TestCase]
    public void AMapThatCannotBeReadFailsTheCompileAndLeavesTheEarlierOutputAsItWas()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0, 3);
        var output = scratch.Compile([red], [scratch.AddMap((red, 1))]);
        var before = TmxAtlasScratch.HashesOfOutput(output);
        var unreadable = scratch.AddUnreadableMap();

        var result = scratch.TryCompile([red], [unreadable]);

        AssertBool(result.Success).IsFalse();
        // The compiler names the map by its full path, the way the file system writes it.
        AssertString(result.Message).Contains(Path.GetFullPath(unreadable));
        // A compile that wrote an empty mapping over the committed one would leave the game with no tile it can find.
        var after = TmxAtlasScratch.HashesOfOutput(output);
        foreach (var (file, hash) in before)
            AssertString(after[file]).OverrideFailureMessage($"{file} changed").IsEqual(hash);
    }

    [TestCase]
    public void AFailedCompileWritesNoOutputFiles()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0);

        var result = scratch.TryCompile([red], [scratch.AddUnreadableMap()]);

        AssertBool(result.Success).IsFalse();
        AssertBool(Directory.Exists(scratch.OutputFolder)).IsFalse();
    }

    [TestCase]
    public void NoMapFileFailsTheCompile()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0);

        var result = scratch.TryCompile([red], []);

        AssertBool(result.Success).IsFalse();
        AssertString(result.Message).Contains("0 map file(s) found");
    }

    [TestCase]
    public void MapsThatReferenceNoCompiledTilesetFailTheCompile()
    {
        using var scratch = new TmxAtlasScratch();
        var red = scratch.AddTileset("red", Red, 0);
        var blue = scratch.AddTileset("blue", Blue, 0);

        var result = scratch.TryCompile([red], [scratch.AddMap((blue, 1))]);

        AssertBool(result.Success).IsFalse();
        AssertString(result.Message).Contains("1 map file(s) found");
    }

    [TestCase]
    public void TheCommittedMappingFilesEachEntryUnderAFirstgidOfTheCatalogMap()
    {
        var firstGids = XDocument.Load(ProjectSettings.GlobalizePath(CatalogMapPath)).Root!
            .Elements("tileset")
            .Select(reference => (string)reference.Attribute("firstgid")!)
            .ToHashSet();

        var sourceIds = EntryCountsBySource(ProjectSettings.GlobalizePath(CommittedMappingPath)).Keys.ToList();

        // The old compiler wrote every entry under source 1, so only one tileset could ever match.
        AssertInt(sourceIds.Count).IsGreater(1);
        AssertThat(sourceIds.All(firstGids.Contains)).IsTrue();
    }

    private static string ColourOfTile(
        int sourceId,
        Vector2I coordinates,
        AtlasMapping.AtlasMappingData? mapping,
        Image atlas)
    {
        var translation = AtlasMapping.Translate(sourceId, coordinates, mapping);
        AssertBool(translation.Mapped)
            .OverrideFailureMessage($"No entry for source {sourceId} at {coordinates}")
            .IsTrue();
        return ColourAtCell(atlas, translation.AtlasCoords);
    }

    private static string ColourAtCell(Image atlas, Vector2I cell)
    {
        const int half = TmxAtlasScratch.TileSize / 2;
        var middle = cell * TmxAtlasScratch.TileSize + new Vector2I(half, half);
        return atlas.GetPixel(middle.X, middle.Y).ToHtml();
    }

    private static Dictionary<string, int> EntryCountsBySource(string mappingPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(mappingPath));
        return document.RootElement.GetProperty("sources").EnumerateObject()
            .ToDictionary(source => source.Name, source => source.Value.EnumerateObject().Count());
    }
}
#endif
