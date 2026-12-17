using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Every biome the game ships has a strip colour in the biome preview of its own, so no strip draws in the magenta
/// that stands in for an unknown biome. Water, cave, volcanic and magical had none and drew magenta (#734). A biome
/// added to tiles.json later fails these tests until it gets a colour.
/// </summary>
[TestSuite]
public class BiomeStripColorsTest
{
    // ASSUMPTION: two strips whose colours lie 0.2 apart in RGB (a range of 0 to 1.73) are told apart at a glance.
    // The two closest of today's colours, forest and swamp, lie 0.245 apart.
    private const float MinimumGap = 0.2f;

    [TestCase]
    public static void EveryBiomeTheGameShipsHasAStripColour()
    {
        var shipped = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths).Keys;

        var withoutColour = BiomesWithoutAColour(shipped);

        AssertThat(shipped.Count).IsGreater(0);
        AssertThat(string.Join(", ", withoutColour)).OverrideFailureMessage(
            $"No strip colour for: {string.Join(", ", withoutColour)}").IsEmpty();
    }

    [TestCase]
    public static void NoShippedBiomeDrawsMagentaOrAColourCloseToAnotherBiomes()
    {
        var ids = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths).Keys.OrderBy(id => id).ToArray();
        var colours = ids.Select(BiomeStripColors.Of).ToArray();
        var tooClose = new List<string>();

        for (var first = 0; first < ids.Length; first++)
        {
            if (Gap(colours[first], BiomeStripColors.Fallback) < MinimumGap)
                tooClose.Add($"{ids[first]} looks like the magenta fallback");

            for (var second = first + 1; second < ids.Length; second++)
                if (Gap(colours[first], colours[second]) < MinimumGap)
                    tooClose.Add($"{ids[first]} and {ids[second]} look alike");
        }

        AssertThat(string.Join("; ", tooClose)).OverrideFailureMessage(
            $"Strip colors too close: {string.Join("; ", tooClose)}").IsEmpty();
    }

    [TestCase]
    public static void ABiomeWithNoColourIsNamedAndDrawsTheFallback()
    {
        var withoutColour = BiomesWithoutAColour(["plains", "lava", "water", "ice"]);

        AssertThat(withoutColour).ContainsExactly("lava", "ice");
        AssertThat(BiomeStripColors.TryGet("lava", out _)).IsFalse();
        AssertThat(BiomeStripColors.Of("lava")).IsEqual(Colors.Magenta);
    }

    [TestCase]
    public static void TheSixOlderBiomesKeepTheirColours()
    {
        var expected = new Dictionary<string, Color>
        {
            { "plains", new Color(0.3f, 0.8f, 0.3f) },
            { "forest", new Color(0.1f, 0.5f, 0.1f) },
            { "desert", new Color(0.9f, 0.8f, 0.4f) },
            { "tundra", new Color(0.7f, 0.9f, 1.0f) },
            { "mountains", new Color(0.5f, 0.5f, 0.5f) },
            { "swamp", new Color(0.3f, 0.4f, 0.2f) }
        };

        foreach (var (id, colour) in expected)
            AssertThat(BiomeStripColors.Of(id)).OverrideFailureMessage($"{id} changed colour").IsEqual(colour);
    }

    private static string[] BiomesWithoutAColour(IEnumerable<string> biomeIds) =>
        biomeIds.Where(id => !BiomeStripColors.TryGet(id, out _)).ToArray();

    private static float Gap(Color a, Color b) =>
        MathF.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B));
}
