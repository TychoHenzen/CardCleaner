#if TOOLS
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using CardCleaner.Addons.TileEditor;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// The tile editor still edits tiles.json, biome lists included (#712 gave tundra and water lists of their own). The
/// editor loads a scratch copy of the committed file and saves back to it, so the committed file is never written.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TileEditorSavesTilesJsonTest
{
    private const string ShippedTilesPath = "res://Data/Tiles/tiles.json";

    private string _scratchFolder = string.Empty;
    private string _scratchPath = string.Empty;

    [BeforeTest]
    public void BeforeTest()
    {
        _scratchFolder = $"user://tile-editor-saves-{Guid.NewGuid():N}";
        Directory.CreateDirectory(ProjectSettings.GlobalizePath(_scratchFolder));
        _scratchPath = $"{_scratchFolder}/tiles.json";
        File.Copy(ProjectSettings.GlobalizePath(ShippedTilesPath), ProjectSettings.GlobalizePath(_scratchPath));
    }

    [AfterTest]
    public void AfterTest()
    {
        // Loading registers the file's custom auto-tile formats for the whole process.
        AutoTileFormatRegistry.ClearCustomFormats();
        var folder = ProjectSettings.GlobalizePath(_scratchFolder);
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    [TestCase]
    public void ALoadAndSaveKeepsEveryBiomeListAsShipped()
    {
        var service = LoadedService();

        var result = service.SaveTiles(compileAtlas: false);

        AssertBool(result.Success).IsTrue();
        AssertString(BiomeLists(_scratchPath, _ => true)).IsEqual(BiomeLists(ShippedTilesPath, _ => true));
        AssertInt(TileCount(_scratchPath)).IsEqual(TileCount(ShippedTilesPath));
    }

    [TestCase]
    public void AnEditedTundraListIsSavedToTilesJsonAndTheOtherBiomesKeepTheirs()
    {
        var service = LoadedService();
        var tundra = service.GetBiome("tundra")!.Clone();
        tundra.PassableTiles.Remove("base_snow4");
        tundra.PassableTiles["base_snow5"] = 0.15f;
        tundra.ForegroundTiles.Add("rocks2");
        service.UpdateBiome(tundra);

        var result = service.SaveTiles(compileAtlas: false);

        AssertBool(result.Success).IsTrue();
        AssertString(BiomeLists(_scratchPath, id => id == "tundra"))
            .IsEqual("tundra: passable base_snow1=0.25 base_snow2=0.4 base_snow3=0.2 base_snow5=0.15"
                     + " | blocked bush5=0.15 hedge2=0.15 mound1=0.25 mound5=0.2 rocks1=0.25 | top rocks1 rocks2");
        AssertString(BiomeLists(_scratchPath, id => id != "tundra"))
            .IsEqual(BiomeLists(ShippedTilesPath, id => id != "tundra"));
    }

    private TileEditorService LoadedService()
    {
        var service = new TileEditorService { TilesPath = _scratchPath };
        service.LoadTiles();
        AssertInt(service.BiomeCount).IsGreater(0);
        return service;
    }

    // One line per biome of the file at path that the filter keeps: its passable and blocked weights (sorted, two
    // decimals, as the editor writes them) and its foreground list.
    private static string BiomeLists(string path, Func<string, bool> keep)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(ProjectSettings.GlobalizePath(path)));
        var lines = json.RootElement.GetProperty("biomes").EnumerateObject()
            .Where(biome => keep(biome.Name))
            .Select(biome =>
                $"{biome.Name}: passable {Weights(biome.Value, "passableTiles")}"
                + $" | blocked {Weights(biome.Value, "blockedTiles")} | top {Foreground(biome.Value)}");
        return string.Join("\n", lines);
    }

    private static string Weights(JsonElement biome, string listName) =>
        string.Join(" ", biome.GetProperty(listName).EnumerateObject()
            .OrderBy(entry => entry.Name, StringComparer.Ordinal)
            .Select(entry => $"{entry.Name}={entry.Value.GetSingle().ToString("0.##", CultureInfo.InvariantCulture)}"));

    private static string Foreground(JsonElement biome) =>
        biome.TryGetProperty("foregroundTiles", out var list)
            ? string.Join(" ", list.EnumerateArray().Select(entry => entry.GetString()))
            : string.Empty;

    private static int TileCount(string path)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(ProjectSettings.GlobalizePath(path)));
        return json.RootElement.GetProperty("tiles").GetArrayLength();
    }
}
#endif
