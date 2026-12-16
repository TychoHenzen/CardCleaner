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
/// The grounds on the tundra, water, forest and mountains lists are art of their own (#711, #712): tundra draws as
/// snow, water as shallow water, forest as leafy green moss and mountains as grey rock. Each ground is read the way the
/// map renderer finds it, as the solid fill of the compiled transition map, and its cell in the compiled atlas picture
/// is averaged. A ground with no cell there, or one that was never compiled into the atlas, fails.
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
    public static void EveryForestAndMountainGroundIsInTheCompiledAtlas()
    {
        foreach (var id in GroundsOf("forest").Concat(GroundsOf("mountains")))
            AssertThat(CellOf(id).GetWidth()).IsEqual(CellSize);
    }

    [TestCase]
    public static void NoForestOrMountainGroundIsTheArtOfAPlainGround()
    {
        var plain = PlainGrounds();
        AssertThat(plain.Count).IsGreater(0);
        var plainCells = plain.Select(id => CellOf(id).GetData()).ToList();

        foreach (var id in GroundsOf("forest").Concat(GroundsOf("mountains")))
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

    // Snow is near white on every channel; water is strongly blue, far above its red.
    private static bool IsSnow(Color color) => color.R >= 0.85f && color.G >= 0.85f && color.B >= 0.85f;

    private static bool IsWater(Color color) => color.B >= 0.85f && color.B - color.R >= 0.4f && color.B > color.G;

    private static List<string> GroundsOf(string biomeId) =>
        Biomes.Value.Get(biomeId)!.PassableTiles.GetAllTileIds().ToList();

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
        var cell = CellOf(groundId);

        var (red, green, blue) = (0f, 0f, 0f);
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
        {
            var pixel = cell.GetPixel(x, y);
            AssertThat(pixel.A).IsEqual(1f);
            red += pixel.R;
            green += pixel.G;
            blue += pixel.B;
        }

        var count = CellSize * CellSize;
        return new Color(red / count, green / count, blue / count);
    }
}
