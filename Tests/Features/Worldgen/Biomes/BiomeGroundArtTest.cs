using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The grounds on the tundra and water lists draw as snow and as shallow water (#712). Each ground is read the way the
/// map renderer finds it, as the solid fill of the compiled transition map, and its cell in the compiled atlas picture
/// is averaged. A ground with no cell there, or one that was never compiled into the atlas, fails.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomeGroundArtTest
{
    private const string AtlasPath = "res://Data/CompiledAtlas/terrain_atlas.png";
    private const int CellSize = 16;

    private static readonly Lazy<Image> Atlas =
        new(() => Image.LoadFromFile(ProjectSettings.GlobalizePath(AtlasPath)));

    private static readonly Lazy<BiomeSet> Biomes = new(() =>
    {
        var registry = new BiomeRegistry();
        registry.RegisterDefaultBiomes(new GodotAssetPaths());
        return registry.ToBiomeSet();
    });

    [TestCase]
    public static void EveryTundraGroundDrawsAsSnow()
    {
        var grounds = GroundsOf("tundra");

        AssertThat(grounds.Count).IsGreater(1);
        foreach (var ground in grounds)
            AssertThat(IsSnow(AverageColor(ground))).OverrideFailureMessage($"{ground} is not snow white").IsTrue();
    }

    [TestCase]
    public static void EveryWaterGroundDrawsAsBlueWater()
    {
        var grounds = GroundsOf("water");

        AssertThat(grounds.Count).IsGreater(1);
        foreach (var ground in grounds)
            AssertThat(IsWater(AverageColor(ground))).OverrideFailureMessage($"{ground} is not water blue").IsTrue();
    }

    [TestCase]
    public static void NoGroundOfAnotherBiomeDrawsAsSnowOrWater()
    {
        var others = Biomes.Value.Biomes
            .Where(biome => biome.Id != "tundra" && biome.Id != "water")
            .SelectMany(biome => biome.PassableTiles.GetAllTileIds())
            .Distinct()
            .ToList();

        // Without other biomes' grounds the check says nothing about the two colour tests above.
        AssertThat(others.Count).IsGreater(5);
        foreach (var ground in others)
        {
            var color = AverageColor(ground);
            AssertThat(IsSnow(color) || IsWater(color)).OverrideFailureMessage($"{ground} looks like snow or water")
                .IsFalse();
        }
    }

    // Snow is near white on every channel; water is strongly blue, far above its red.
    private static bool IsSnow(Color color) => color.R >= 0.85f && color.G >= 0.85f && color.B >= 0.85f;

    private static bool IsWater(Color color) => color.B >= 0.85f && color.B - color.R >= 0.4f && color.B > color.G;

    private static List<string> GroundsOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToList();

    /// <summary>The mean colour of the cell the renderer draws for a ground that no auto-tile covers.</summary>
    private static Color AverageColor(string groundId)
    {
        var cell = GameTransitionResolver.Shared.ResolveSolidFill(groundId);
        AssertThat(cell.HasValue).OverrideFailureMessage($"{groundId} has no cell in the compiled atlas").IsTrue();

        var (red, green, blue) = (0f, 0f, 0f);
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
        {
            var pixel = Atlas.Value.GetPixel(cell!.Value.X * CellSize + x, cell.Value.Y * CellSize + y);
            red += pixel.R;
            green += pixel.G;
            blue += pixel.B;
        }

        var count = CellSize * CellSize;
        return new Color(red / count, green / count, blue / count);
    }
}
