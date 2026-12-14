#if TOOLS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CardCleaner.Addons.TileEditor;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// A biome list in tiles.json can name a tile that tiles.json defines no tile for: the lists name the tiles of the
/// game's own catalog, which the editor does not load. The pool panel still shows a row for every such name, so the
/// entry can be reweighted or removed and is written back as it was read.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomePoolListRowsTest
{
    private const string ShippedTilesPath = "res://Data/Tiles/tiles.json";

    [TestCase]
    public static void ANameWithNoTileGetsARowOnItsList()
    {
        var service = ServiceWithPlains();
        var section = AutoFree(new BiomeSection("plains", service))!;
        AddNode(section);

        section.RefreshTiles();

        AssertInt(Rows(section).Count).IsEqual(3);
        AssertString(RowName(Rows(section)[0])).IsEqual("base_grass7");
    }

    [TestCase]
    public static void TheWeightOfANameWithNoTileIsEditedInPlace()
    {
        var service = ServiceWithPlains();
        var section = AutoFree(new BiomeSection("plains", service))!;
        AddNode(section);
        section.RefreshTiles();

        Rows(section)[0].FindChildren("*", "SpinBox", true, false).OfType<SpinBox>().Single().Value = 0.9;

        var plains = service.GetBiome("plains")!;
        AssertFloat(plains.PassableTiles["base_grass7"]).IsEqualApprox(0.9f, 0.001f);
        AssertInt(plains.PassableTiles.Count).IsEqual(2);
    }

    [TestCase]
    public static void ANameWithNoTileIsRemovedFromItsList()
    {
        var service = ServiceWithPlains();
        var section = AutoFree(new BiomeSection("plains", service))!;
        AddNode(section);
        section.RefreshTiles();

        Rows(section)[0].FindChildren("*", "Button", true, false).OfType<Button>().Single()
            .EmitSignal(BaseButton.SignalName.Pressed);

        var plains = service.GetBiome("plains")!;
        AssertBool(plains.PassableTiles.ContainsKey("base_grass7")).IsFalse();
        AssertBool(plains.PassableTiles.ContainsKey("base_grass8")).IsTrue();
        AssertInt(plains.BlockedTiles.Count).IsEqual(1);
    }

    [TestCase]
    public static async Task EveryNameOnTheShippedListsShowsInThePanel()
    {
        // The editor catalog stays empty here, so no shipped name resolves to a tile: the case the shipped lists
        // are in, since they name the tiles of the game's catalog.
        var shipped = ShippedBiomes();
        var service = new TileEditorService();
        foreach (var biome in shipped)
            AssertBool(service.AddBiome(biome)).IsTrue();

        var panel = AutoFree(new BiomePoolPanel(service))!;
        AddNode(panel);
        service.EmitSignal(TileEditorService.SignalName.BiomesLoaded);
        await BoundedWait.ProcessFrames(2);

        var shown = Rows(panel).Select(RowName).ToList();
        var listed = shipped.SelectMany(biome => biome.PassableTiles.Keys.Concat(biome.BlockedTiles.Keys)).ToList();
        AssertInt(listed.Count).IsGreater(0);
        AssertInt(shown.Count).IsEqual(listed.Count);
        AssertArray(listed.Distinct().Except(shown).ToArray()).IsEmpty();
    }

    // A plains biome whose lists name tiles the service has no tile for.
    private static TileEditorService ServiceWithPlains()
    {
        var service = new TileEditorService();
        var plains = new EditableBiome
        {
            Id = "plains",
            DisplayName = "Plains",
            PassableTiles = new Dictionary<string, float> { ["base_grass7"] = 0.6f, ["base_grass8"] = 0.4f },
            BlockedTiles = new Dictionary<string, float> { ["rocks1"] = 1f }
        };
        AssertBool(service.AddBiome(plains)).IsTrue();
        return service;
    }

    // The biomes of the committed tiles.json, with the lists as written there.
    private static List<EditableBiome> ShippedBiomes()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(ProjectSettings.GlobalizePath(ShippedTilesPath)));
        return json.RootElement.GetProperty("biomes").EnumerateObject()
            .Select(biome => new EditableBiome
            {
                Id = biome.Name,
                DisplayName = biome.Name,
                PassableTiles = Weights(biome.Value, "passableTiles"),
                BlockedTiles = Weights(biome.Value, "blockedTiles")
            })
            .ToList();
    }

    private static Dictionary<string, float> Weights(JsonElement biome, string listName) =>
        biome.GetProperty(listName).EnumerateObject()
            .ToDictionary(entry => entry.Name, entry => entry.Value.GetSingle());

    private static List<BiomeTileEntry> Rows(Node root) =>
        root.FindChildren("*", "HBoxContainer", true, false).OfType<BiomeTileEntry>().ToList();

    // The name label's tooltip starts with the name the row stands for.
    private static string RowName(BiomeTileEntry row) =>
        row.GetChildren().OfType<Label>().Single().TooltipText.Split('\n')[0];
}
#endif
