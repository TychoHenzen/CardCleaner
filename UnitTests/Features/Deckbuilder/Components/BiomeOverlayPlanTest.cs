using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The biome overlay tints a cell in the color of its biome. A biome with no color in the overlay's table gets no tint
/// at all, so its own ground art shows as the player is meant to see it: the water biome's shallow water was drawn
/// under a magenta stand-in before (#712).
/// </summary>
[TestSuite]
public class BiomeOverlayPlanTest
{
    [TestCase]
    public static void ABiomeWithoutAColorGetsNoTintAndAListedOneStillDoes()
    {
        var biomes = new[,] { { "tundra", "water" }, { "plains", "cave" } };

        var drawing = BiomeOverlayPlan.Plan(MapOf(biomes));

        AssertThat(drawing.Cells.Select(tinted => tinted.Cell).ToArray())
            .ContainsExactlyInAnyOrder(new Vector2I(0, 0), new Vector2I(0, 1));
        AssertThat(drawing.Cells.Select(tinted => tinted.BiomeId).ToArray())
            .ContainsExactlyInAnyOrder("tundra", "plains");
    }

    [TestCase]
    public static void AMapOfUnlistedBiomesGetsNoTintAtAll()
    {
        var drawing = BiomeOverlayPlan.Plan(MapOf(new[,] { { "water", "water" }, { "volcanic", "magical" } }));

        AssertThat(drawing.Cells.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheReportCountsEveryBiomeOfTheMapListedOrNot()
    {
        var drawing = BiomeOverlayPlan.Plan(MapOf(new[,] { { "plains", "plains" }, { "plains", "water" } }));

        AssertThat(drawing.Report.ToArray()).ContainsExactly(
            "[BIOME OVERLAY] Biome distribution from map data:",
            $"  plains: 3 tiles ({75f:F1}%)",
            $"  water: 1 tiles ({25f:F1}%)");
    }

    [TestCase]
    public static void AMapWithoutBiomeDataSaysSoAndDrawsNothing()
    {
        var map = Substitute.For<IGridMap>();
        map.BiomeMap.Returns((string[,]?)null);

        var drawing = BiomeOverlayPlan.Plan(map);

        AssertThat(drawing.Cells.Count).IsEqual(0);
        AssertThat(drawing.Report.ToArray()).ContainsExactly("[BIOME OVERLAY] No biome data available");
    }

    [TestCase]
    public static void EveryTintIsSemiTransparent()
    {
        AssertThat(BiomeOverlayPlan.Tints.Count).IsEqual(6);
        AssertThat(BiomeOverlayPlan.Tints.Values.All(color => color.A == 0.4f)).IsTrue();
    }

    private static IGridMap MapOf(string[,] biomes)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(biomes.GetLength(1), biomes.GetLength(0)));
        map.BiomeMap.Returns(biomes);
        map.GetBiomeAt(Arg.Any<Vector2I>()).Returns(call =>
        {
            var cell = call.Arg<Vector2I>();
            return biomes[cell.Y, cell.X];
        });
        return map;
    }
}
