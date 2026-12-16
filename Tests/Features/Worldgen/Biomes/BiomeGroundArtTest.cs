using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The grounds on the tundra and water lists draw as snow and as shallow water (#712), those on the cave list as a dark
/// brown cave floor and those on the volcanic list as dark rock and cooled lava (#714). Each ground is read the way the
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

    [TestCase]
    public static void EveryCaveGroundDrawsAsADarkBrownCaveFloor()
    {
        var grounds = GroundsOf("cave");

        AssertThat(grounds.Count).IsGreater(1);
        foreach (var ground in grounds)
        {
            var color = AverageColor(ground);
            AssertThat(IsDark(color) && color.R > color.G && color.G > color.B)
                .OverrideFailureMessage($"{ground} is not dark brown: {color}").IsTrue();
        }
    }

    [TestCase]
    public static void EveryVolcanicGroundDrawsAsDarkRockOrCooledLava()
    {
        var grounds = GroundsOf("volcanic");

        AssertThat(grounds.Count).IsGreater(1);
        foreach (var ground in grounds)
        {
            var color = AverageColor(ground);
            AssertThat(IsDark(color) && color.R > color.G && color.R > color.B)
                .OverrideFailureMessage($"{ground} is not dark reddish rock: {color}").IsTrue();
        }

        // Cooled lava is dark rock with glowing cracks; the rock beside it has none.
        var cooledLava = grounds.Where(ground => GlowPixels(ground) > 0).ToList();
        AssertThat(cooledLava.Count).IsGreater(1);
        AssertThat(grounds.Except(cooledLava).Count()).IsGreater(0);
    }

    [TestCase]
    public static void PlainsAndDesertGroundsAreNotDarkSoCaveAndVolcanicAreToldApartFromThem()
    {
        var grounds = GroundsOf("plains").Concat(GroundsOf("desert")).ToList();

        AssertThat(grounds.Count).IsGreater(5);
        foreach (var ground in grounds)
            AssertThat(IsDark(AverageColor(ground))).OverrideFailureMessage($"{ground} is as dark as a cave").IsFalse();
    }

    // Snow is near white on every channel; water is strongly blue, far above its red.
    private static bool IsSnow(Color color) => color.R >= 0.85f && color.G >= 0.85f && color.B >= 0.85f;

    private static bool IsWater(Color color) => color.B >= 0.85f && color.B - color.R >= 0.4f && color.B > color.G;

    // Dark is no channel above 40 percent: the cave and volcanic grounds peak at 36 percent, and the grass, sand and
    // dirt of the other biomes start at 65 percent.
    private static bool IsDark(Color color) => Math.Max(color.R, Math.Max(color.G, color.B)) <= 0.4f;

    private static List<string> GroundsOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToList();

    /// <summary>The mean colour of the cell the renderer draws for a ground that no auto-tile covers.</summary>
    private static Color AverageColor(string groundId)
    {
        var (red, green, blue) = (0f, 0f, 0f);
        var pixels = PixelsOf(groundId);
        foreach (var pixel in pixels)
        {
            red += pixel.R;
            green += pixel.G;
            blue += pixel.B;
        }

        return new Color(red / pixels.Count, green / pixels.Count, blue / pixels.Count);
    }

    /// <summary>The pixels of that cell that glow: bright orange or red, as lava cracks do.</summary>
    private static int GlowPixels(string groundId) =>
        PixelsOf(groundId).Count(pixel => pixel.R >= 0.8f && pixel.G <= 0.7f && pixel.B <= 0.3f);

    private static List<Color> PixelsOf(string groundId)
    {
        var cell = GameTransitionResolver.Shared.ResolveSolidFill(groundId);
        AssertThat(cell.HasValue).OverrideFailureMessage($"{groundId} has no cell in the compiled atlas").IsTrue();

        var pixels = new List<Color>(CellSize * CellSize);
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
            pixels.Add(Atlas.Value.GetPixel(cell!.Value.X * CellSize + x, cell.Value.Y * CellSize + y));

        return pixels;
    }
}
