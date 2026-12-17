using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The grounds on the tundra, water, forest, mountains, swamp, magical, cave and volcanic lists are art of their own
/// (#711 to #714): tundra draws as snow, water as shallow water, forest as leafy green moss, mountains as grey rock,
/// swamp as dark mud and moss, magical as violet and mauve sparkling floors, cave as a dark brown cave floor and
/// volcanic as dark rock and cooled lava. Each ground is read the way the map renderer finds it, as the solid fill of
/// the compiled transition map, and its cell in the compiled atlas picture is averaged. A ground with no cell there,
/// or one that was never compiled into the atlas, fails. These are colour checks on the atlas: how the biomes look
/// side by side is judged in a rendered frame (E9 of #713, E11 of #714).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomeGroundArtTest
{
    private const string AtlasPath = "res://Data/CompiledAtlas/terrain_atlas.png";
    private const int CellSize = 16;

    // A grey cell has its strongest and weakest channel within this share of the strongest one.
    private const float GreyShare = 0.15f;

    // A textured cell has pixels that stray from its mean colour by more than this, on average (0 to 1 per channel).
    // The forest cells' moss and leaf shapes measure 0.05 to 0.10; the flat plain grass grounds measure 0 to 0.015.
    private const float TexturedContrast = 0.03f;

    // A swamp ground is dark: its strongest mean channel stays at or below this. The marsh moss measures 0.31 and the
    // mud 0.40; the plain, forest, sand, snow and water grounds are all lighter, and the grey rocks have no hue.
    private const float MurkyBrightness = 0.5f;

    // The green of a swamp mud ground is at least this share of its red (the marsh mud measures 0.89, the cave grounds
    // at most 0.76 and the volcanic ones at most 0.70).
    private const float MudGreenShare = 0.82f;

    // A magical ground is violet or mauve: its green stays at least this far below the weaker of its red and blue. The
    // violet floor measures 0.07 and the mauve 0.09; no ground of another biome comes near it.
    private const float VioletMargin = 0.04f;

    // The biomes whose grounds are told apart from the plain ones by their art (tundra and water by colour alone).
    private static readonly string[] OwnArtBiomes = { "forest", "mountains", "swamp", "magical" };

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
        var others = GroundsOfOtherBiomes("tundra", "water");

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
    public static void EveryForestMountainSwampAndMagicalGroundIsInTheCompiledAtlas()
    {
        foreach (var id in OwnArtGrounds())
            AssertThat(CellOf(id).GetWidth()).IsEqual(CellSize);
    }

    [TestCase]
    public static void NoForestMountainSwampOrMagicalGroundIsTheArtOfAPlainGround()
    {
        var plain = PlainGrounds();
        AssertThat(plain.Count).IsGreater(0);
        var plainCells = plain.Select(id => CellOf(id).GetData()).ToList();

        foreach (var id in OwnArtGrounds())
        {
            var data = CellOf(id).GetData();
            AssertThat(plainCells.Any(plainData => plainData.SequenceEqual(data)))
                .OverrideFailureMessage($"{id} draws the same art as a plain grass, dirt or sand ground")
                .IsFalse();
        }
    }

    [TestCase]
    public static void ForestGroundsAreLeafyGreenAndMountainGroundsAreGrey()
    {
        foreach (var id in GroundsOf("forest"))
        {
            var mean = AverageColor(id);
            AssertThat(mean.G > mean.R && mean.G > mean.B)
                .OverrideFailureMessage($"{id} is not green (mean {mean})")
                .IsTrue();
        }

        foreach (var id in GroundsOf("mountains"))
        {
            var mean = AverageColor(id);
            var strongest = Mathf.Max(mean.R, Mathf.Max(mean.G, mean.B));
            var weakest = Mathf.Min(mean.R, Mathf.Min(mean.G, mean.B));
            AssertThat((strongest - weakest) / strongest)
                .OverrideFailureMessage($"{id} is not grey (mean {mean})")
                .IsLess(GreyShare);
        }
    }

    /// <summary>
    /// What makes a forest floor tell apart from plains grass is its moss and leaf shapes, not its green: the mean
    /// colours of forest_moss (101, 185, 139) and base_grass1 (107, 178, 130) are near each other, so a colour test
    /// passes either. A flat plain ground has no such shapes (a look checked in a rendered frame of a map with forest,
    /// mountain and plains cards, #711).
    /// </summary>
    [TestCase]
    public static void ForestGroundsAreTexturedWhereEveryPlainGroundIsFlat()
    {
        var plain = PlainGrounds();
        AssertThat(plain.Count).IsGreater(0);
        // The bar only tells the two apart while every plain ground lies below it.
        foreach (var id in plain)
            AssertThat(Contrast(id)).OverrideFailureMessage($"{id} is textured like a forest floor").IsLess(
                TexturedContrast);

        var forest = GroundsOf("forest");
        AssertThat(forest.Count).IsGreater(1);
        foreach (var id in forest)
            AssertThat(Contrast(id)).OverrideFailureMessage($"{id} is as flat as a plain ground").IsGreater(
                TexturedContrast);
    }

    /// <summary>
    /// A swamp is dark mud and moss and nothing else: every ground on its list is murky mud (brown) or murky moss
    /// (green), and the list holds some of each (#713).
    /// </summary>
    [TestCase]
    public static void SwampGroundsAreDarkMudAndMoss()
    {
        var means = GroundsOf("swamp").ToDictionary(id => id, AverageColor);

        AssertThat(means.Count).IsGreater(1);
        foreach (var (id, mean) in means)
            AssertThat(IsMurkyMud(mean) || IsMurkyMoss(mean))
                .OverrideFailureMessage($"{id} is neither dark mud nor dark moss (mean {mean})").IsTrue();

        AssertThat(means.Values.Any(IsMurkyMud)).OverrideFailureMessage("the swamp list has no mud ground").IsTrue();
        AssertThat(means.Values.Any(IsMurkyMoss)).OverrideFailureMessage("the swamp list has no moss ground").IsTrue();
    }

    [TestCase]
    public static void MagicalGroundsAreVioletOrMauve()
    {
        var grounds = GroundsOf("magical");

        AssertThat(grounds.Count).IsGreater(1);
        foreach (var id in grounds)
        {
            var mean = AverageColor(id);
            AssertThat(IsViolet(mean)).OverrideFailureMessage($"{id} is not violet or mauve (mean {mean})").IsTrue();
        }
    }

    /// <summary>
    /// What makes a swamp and a magical area tell apart at a glance is that no other biome draws such a ground, so a
    /// dark mud or moss ground, or a violet one, on another biome's list would blur them (E9 of #713).
    /// </summary>
    [TestCase]
    public static void NoGroundOfAnotherBiomeLooksLikeASwampOrMagicalGround()
    {
        var notSwamp = GroundsOfOtherBiomes("swamp");
        var notMagical = GroundsOfOtherBiomes("magical");

        // Without other biomes' grounds the check says nothing about the colour tests above.
        AssertThat(notSwamp.Count).IsGreater(5);
        AssertThat(notMagical.Count).IsGreater(5);
        foreach (var id in notSwamp)
        {
            var mean = AverageColor(id);
            AssertThat(IsMurkyMud(mean) || IsMurkyMoss(mean)).OverrideFailureMessage($"{id} looks like swamp ground")
                .IsFalse();
        }

        foreach (var id in notMagical)
            AssertThat(IsViolet(AverageColor(id))).OverrideFailureMessage($"{id} looks like magical ground").IsFalse();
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

    // Dark is no channel above 40 percent: the cave and volcanic grounds peak at 36 percent, and the plain grass, dirt
    // and sand start at 65 percent. The swamp's mud (40 percent) and moss (31 percent) are as dark, so darkness alone
    // does not tell a cave from a swamp; IsMurkyMud does that by hue.
    private static bool IsDark(Color color) => Math.Max(color.R, Math.Max(color.G, color.B)) <= 0.4f;

    // Dark mud is olive brown, red leading and blue weakest, with green at least 82 percent of the red: the marsh mud
    // measures 89 percent, while the cave floors reach at most 76 percent and the volcanic rock and lava at most 70, so
    // their redder brown is not swamp mud. Dark moss is green. Plain dirt has equal green and blue.
    private static bool IsMurkyMud(Color color) =>
        color.R > color.G && color.G > color.B && color.R <= MurkyBrightness && color.G >= MudGreenShare * color.R;

    private static bool IsMurkyMoss(Color color) =>
        color.G > color.R && color.G > color.B && color.G <= MurkyBrightness;

    private static bool IsViolet(Color color) => color.G + VioletMargin <= Mathf.Min(color.R, color.B);

    private static List<string> GroundsOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToList();

    private static List<string> GroundsOfOtherBiomes(params string[] biomeIds) =>
        Biomes.Value.Biomes
            .Where(biome => !biomeIds.Contains(biome.Id))
            .SelectMany(biome => biome.PassableTiles.GetAllTileIds())
            .Distinct()
            .ToList();

    private static List<string> OwnArtGrounds() => OwnArtBiomes.SelectMany(GroundsOf).ToList();

    /// <summary>The plain grass, dirt and sand grounds of the loaded catalog.</summary>
    private static List<string> PlainGrounds() =>
        TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())).TileIds
            .Where(id => Regex.IsMatch(id, "^base_(grass|dirt|sand)\\d+$")).ToList();

    /// <summary>The cell the renderer draws for a ground that no auto-tile covers.</summary>
    private static Image CellOf(string groundId)
    {
        var cell = GameTransitionResolver.Shared.ResolveSolidFill(groundId);
        AssertThat(cell.HasValue).OverrideFailureMessage($"{groundId} has no cell in the compiled atlas").IsTrue();

        return Atlas.Value.GetRegion(new Rect2I(cell!.Value.X * CellSize, cell.Value.Y * CellSize, CellSize, CellSize));
    }

    /// <summary>
    /// How far the pixels of the cell the renderer draws for a ground stray from the cell's mean colour, averaged over
    /// the pixels and the three channels. A flat colour is 0.
    /// </summary>
    private static float Contrast(string groundId)
    {
        var cell = CellOf(groundId);
        var mean = AverageColor(groundId);

        var total = 0f;
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
        {
            var pixel = cell.GetPixel(x, y);
            total += (Mathf.Abs(pixel.R - mean.R) + Mathf.Abs(pixel.G - mean.G) + Mathf.Abs(pixel.B - mean.B)) / 3f;
        }

        return total / (CellSize * CellSize);
    }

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

    /// <summary>Every pixel of the cell the renderer draws for a ground that no auto-tile covers, all opaque.</summary>
    private static List<Color> PixelsOf(string groundId)
    {
        var cell = CellOf(groundId);
        var pixels = new List<Color>(CellSize * CellSize);
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
        {
            var pixel = cell.GetPixel(x, y);
            AssertThat(pixel.A).IsEqual(1f);
            pixels.Add(pixel);
        }

        return pixels;
    }
}
