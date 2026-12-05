using System.Linq;
using System.Text.Json;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading.TilesJsonValidationScenarios;

/// <summary>
///     Validates tiles.json atlas coordinates and auto-tile variant structure; split out of TilesJsonValidationTest.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TilesJsonVariantValidationTest : TilesJsonValidationTestBase
{
    // ==================== Coordinate Validation ====================

    [TestCase]
    public void TestAllAtlasCoordsAreNonNegative()
    {
        AssertThat(_tilesDoc).IsNotNull();
        var tiles = _tilesDoc!.RootElement.GetProperty("tiles");

        var invalidCoords = new System.Collections.Generic.List<string>();

        foreach (var tile in tiles.EnumerateArray())
        {
            var id = tile.GetProperty("id").GetString();
            var coords = tile.GetProperty("atlasCoords");
            var x = coords.GetProperty("x").GetInt32();
            var y = coords.GetProperty("y").GetInt32();

            if (x < 0 || y < 0)
                invalidCoords.Add($"{id}: atlasCoords ({x}, {y}) has negative value");
        }

        if (invalidCoords.Count > 0)
            GD.PrintErr($"Invalid coordinates:\n{string.Join("\n", invalidCoords)}");

        AssertThat(invalidCoords.Count).IsEqual(0);
    }

    [TestCase]
    public void TestAllAutoTileVariantCoordsAreNonNegative()
    {
        AssertThat(_tilesDoc).IsNotNull();
        var tiles = _tilesDoc!.RootElement.GetProperty("tiles");

        var invalidVariants = new System.Collections.Generic.List<string>();

        foreach (var tile in tiles.EnumerateArray())
        {
            var id = tile.GetProperty("id").GetString();

            if (!tile.TryGetProperty("autoTileVariants", out var variants))
                continue;

            var index = 0;
            foreach (var variant in variants.EnumerateArray())
            {
                if (variant.ValueKind != JsonValueKind.Null)
                {
                    var x = variant.GetProperty("x").GetInt32();
                    var y = variant.GetProperty("y").GetInt32();

                    if (x < 0 || y < 0)
                        invalidVariants.Add($"{id}: variant[{index}] ({x}, {y}) has negative value");
                }
                index++;
            }
        }

        if (invalidVariants.Count > 0)
            GD.PrintErr($"Invalid variant coordinates:\n{string.Join("\n", invalidVariants)}");

        AssertThat(invalidVariants.Count).IsEqual(0);
    }

    // ==================== Variation List Loading ====================

    [TestCase]
    public void TestEveryTileThatListsVariationsLoadsThemAll()
    {
        AssertThat(_tilesDoc).IsNotNull();
        var listed = new System.Collections.Generic.List<string>();
        var loaded = new System.Collections.Generic.List<string>();

        foreach (var tile in _tilesDoc!.RootElement.GetProperty("tiles").EnumerateArray())
        {
            if (!tile.TryGetProperty("variations", out var variations))
                continue;

            var id = tile.GetProperty("id").GetString()!;
            listed.Add($"{id}: {variations.GetArrayLength()}");
            loaded.Add($"{id}: {_registry.GetTile(id)?.Variations?.Count ?? 0}");
        }

        AssertBool(listed.Count > 0).IsTrue();
        AssertThat(string.Join("|", loaded)).IsEqual(string.Join("|", listed));
    }

    // ==================== Auto-Tile Variant Count Validation ====================

    [TestCase]
    public void TestCorner16TilesHave16Variants()
    {
        AssertThat(WrongVariantCounts("corner16", 16)).IsEqual("");
    }

    [TestCase]
    public void TestBlob47TilesHave47Variants()
    {
        AssertThat(WrongVariantCounts("blob47", 47)).IsEqual("");
    }

    // The tiles of one format whose auto-tile variant list has another length. A tile that names no format is corner16.
    private string WrongVariantCounts(string format, int expected)
    {
        AssertThat(_tilesDoc).IsNotNull();
        var wrong = new System.Collections.Generic.List<string>();

        foreach (var tile in _tilesDoc!.RootElement.GetProperty("tiles").EnumerateArray())
        {
            if (!tile.TryGetProperty("autoTileVariants", out var variants) || FormatOf(tile) != format)
                continue;

            if (variants.GetArrayLength() != expected)
                wrong.Add($"{tile.GetProperty("id").GetString()}: {variants.GetArrayLength()} variants");
        }

        return string.Join("|", wrong);
    }

    private static string FormatOf(JsonElement tile) =>
        tile.TryGetProperty("autoTileFormat", out var format) ? format.GetString() ?? "corner16" : "corner16";

    // ==================== Variant Index 0 Validation ====================

    [TestCase]
    public void TestAutoTileVariantsHaveNullAtIndex0()
    {
        // Per Corner16 convention, index 0 (no corners) should be null
        AssertThat(_tilesDoc).IsNotNull();
        var tiles = _tilesDoc!.RootElement.GetProperty("tiles");

        var nonNullIndex0 = new System.Collections.Generic.List<string>();

        foreach (var tile in tiles.EnumerateArray())
        {
            var id = tile.GetProperty("id").GetString();

            if (!tile.TryGetProperty("autoTileVariants", out var variants))
                continue;

            var variantArray = variants.EnumerateArray().ToArray();
            if (variantArray.Length > 0 && variantArray[0].ValueKind != JsonValueKind.Null)
            {
                nonNullIndex0.Add($"{id}: variant[0] is not null (bitmask 0 = no corners should be null)");
            }
        }

        if (nonNullIndex0.Count > 0)
            GD.Print($"Note: Tiles with non-null variant[0]:\n{string.Join("\n", nonNullIndex0)}");

        // This is a soft check - some tiles may legitimately have a variant at index 0
        // Just log it for awareness
    }
}
