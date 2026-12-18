using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The biome preview draws one strip for each biome of the split it is given, as wide as the biome's share, with the
/// biome's name and percentage on it. Water, cave, volcanic and magical strips drew the same magenta stand-in; each of
/// the ten biomes the game ships draws a color of its own now (#734).
/// </summary>
[TestSuite]
public class BiomeStripLayoutTest
{
    private const float ContainerWidth = 400f;
    private static readonly Vector2 Container = new(ContainerWidth, 300f);

    [TestCase]
    public static void WaterCaveVolcanicAndMagicalEachDrawAColorOfTheirOwn()
    {
        var split = new Dictionary<string, float>
        {
            { "water", 0.25f }, { "cave", 0.25f }, { "volcanic", 0.25f }, { "magical", 0.25f }
        };

        var strips = BiomeStripLayout.Strips(split);
        var bounds = BiomeStripLayout.Layout(strips, Container);

        AssertThat(strips.Select(strip => strip.BiomeId).ToArray())
            .ContainsExactlyInAnyOrder("water", "cave", "volcanic", "magical");
        AssertThat(strips.Select(strip => strip.PercentText).Distinct().ToArray()).ContainsExactly("25%");
        foreach (var strip in bounds)
            AssertThat(strip.Strip.Size.X).IsEqualApprox(ContainerWidth / 4, 1f);
        AssertThat(strips.Select(strip => strip.Fill).Distinct().Count()).IsEqual(4);
        AssertThat(strips.Any(strip => strip.Fill == Colors.Magenta)).IsFalse();
    }

    [TestCase]
    public static void EachOfTheTenShippedBiomesDrawsADifferentColorAndNoneIsMagenta()
    {
        string[] shipped =
        [
            "plains", "forest", "desert", "tundra", "mountains", "swamp", "water", "cave", "volcanic", "magical"
        ];

        var strips = BiomeStripLayout.Strips(shipped.ToDictionary(id => id, _ => 0.1f));

        AssertThat(strips.Count).IsEqual(10);
        AssertThat(strips.Select(strip => strip.Fill).Distinct().Count()).IsEqual(10);
        AssertThat(strips.Any(strip => strip.Fill == Colors.Magenta)).IsFalse();
    }

    [TestCase]
    public static void AnOlderBiomeKeepsItsColorItsWidthAndItsLabelsWithTheContrastingTextColor()
    {
        var split = new Dictionary<string, float> { { "plains", 0.5f }, { "desert", 0.3f }, { "forest", 0.2f } };

        var strips = BiomeStripLayout.Strips(split);
        var bounds = BiomeStripLayout.Layout(strips, Container);

        // Largest share first: width is the share of the container.
        AssertThat(strips.Select(strip => strip.BiomeId).ToArray()).ContainsExactly("plains", "desert", "forest");
        AssertThat(strips.Select(strip => strip.PercentText).ToArray()).ContainsExactly("50%", "30%", "20%");
        AssertThat(strips.Select(strip => strip.Fill).ToArray()).ContainsExactly(
            new Color(0.3f, 0.8f, 0.3f), new Color(0.9f, 0.8f, 0.4f), new Color(0.1f, 0.5f, 0.1f));
        AssertThat(bounds[0].Strip.Size.X).IsEqualApprox(ContainerWidth * 0.5f, 1f);
        AssertThat(bounds[1].Strip.Size.X).IsEqualApprox(ContainerWidth * 0.3f, 1f);
        AssertThat(bounds[2].Strip.Size.X).IsEqualApprox(ContainerWidth * 0.2f, 1f);
        // Light strips take black text, the dark forest strip takes white.
        AssertThat(strips.Select(strip => strip.TextColor).ToArray())
            .ContainsExactly(Colors.Black, Colors.Black, Colors.White);
    }

    [TestCase]
    public static void StripsSitSideBySideWithTheirLabelsInsetAndTheNameAtTheTop()
    {
        var strips = BiomeStripLayout.Strips(new Dictionary<string, float> { { "plains", 0.5f }, { "desert", 0.5f } });

        var bounds = BiomeStripLayout.Layout(strips, Container);

        AssertThat(bounds[0].Strip).IsEqual(new Rect2(0, 0, 200, 300));
        AssertThat(bounds[1].Strip).IsEqual(new Rect2(200, 0, 200, 300));
        AssertThat(bounds[1].Name).IsEqual(new Rect2(204, 4, 192, 20));
        AssertThat(bounds[1].Percent).IsEqual(new Rect2(200, 140, 200, 20));
    }

    [TestCase]
    public static void ASplitWithNoShareWorthDrawingHasNoDataAndNoStrips()
    {
        var split = new Dictionary<string, float> { { "plains", 0f }, { "forest", 0.001f } };

        AssertThat(BiomeStripLayout.HasData(split)).IsFalse();
        AssertThat(BiomeStripLayout.HasData(new Dictionary<string, float>())).IsFalse();
        AssertThat(BiomeStripLayout.Strips(split).Count).IsEqual(0);
    }

    [TestCase]
    public static void AContainerWithNoAreaGetsNoBounds()
    {
        var strips = BiomeStripLayout.Strips(new Dictionary<string, float> { { "plains", 1f } });

        AssertThat(BiomeStripLayout.Layout(strips, new Vector2(0, 100)).Count).IsEqual(0);
        AssertThat(BiomeStripLayout.Layout(strips, new Vector2(100, 0)).Count).IsEqual(0);
    }
}
