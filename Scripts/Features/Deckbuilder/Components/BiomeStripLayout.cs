using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One biome's strip of the preview: its name, the percentage it shows, and the colors it draws in.</summary>
internal readonly record struct BiomeStrip(string BiomeId, string PercentText, Color Fill, Color TextColor);

/// <summary>Where the strip, its name label and its percentage label sit inside the strips container.</summary>
internal readonly record struct BiomeStripBounds(Rect2 Strip, Rect2 Name, Rect2 Percent);

/// <summary>
/// What the biome distribution preview draws for a split of biome shares: which biomes get a strip, in which order,
/// with which colors, and where each strip and its labels sit. Each strip is as wide as its share.
/// </summary>
internal static class BiomeStripLayout
{
    /// <summary>A share at or below this is drawn as no strip at all.</summary>
    private const float MinShare = 0.001f;
    private const float NameLabelInset = 4f;
    private const float LabelHeight = 20f;

    /// <summary>Whether any biome of the split has a share worth drawing.</summary>
    internal static bool HasData(IReadOnlyDictionary<string, float> distribution) =>
        distribution.Count > 0 && distribution.Values.Any(share => share > MinShare);

    /// <summary>The strips of the split, the largest share first.</summary>
    internal static IReadOnlyList<BiomeStrip> Strips(IReadOnlyDictionary<string, float> distribution) =>
        distribution
            .Where(entry => entry.Value > MinShare)
            .OrderByDescending(entry => entry.Value)
            .Select(entry => StripOf(entry.Key, entry.Value))
            .ToList();

    /// <summary>
    /// The bounds of each strip in a container of this size. The strips share the container's width by the
    /// percentages they show, side by side. A strip whose percentage cannot be read gets no bounds, and a container
    /// with no area or strips that show no percentage get none at all.
    /// </summary>
    internal static IReadOnlyList<BiomeStripBounds> Layout(IReadOnlyList<BiomeStrip> strips, Vector2 container)
    {
        if (strips.Count == 0 || container.X <= 0 || container.Y <= 0)
            return [];

        var percents = strips.Select(strip => ReadPercent(strip.PercentText)).ToList();
        var total = percents.Sum(percent => percent ?? 0f);
        if (total <= 0)
            return [];

        var bounds = new List<BiomeStripBounds>();
        var currentX = 0f;
        foreach (var percent in percents)
        {
            if (percent is not { } share)
            {
                bounds.Add(default);
                continue;
            }

            var width = share / total * container.X;
            bounds.Add(new BiomeStripBounds(
                new Rect2(currentX, 0, width, container.Y),
                new Rect2(currentX + NameLabelInset, NameLabelInset, width - 2 * NameLabelInset, LabelHeight),
                new Rect2(currentX, container.Y / 2 - LabelHeight / 2, width, LabelHeight)));
            currentX += width;
        }

        return bounds;
    }

    /// <summary>Black text on a light background and white text on a dark one, for readability.</summary>
    internal static Color ContrastColor(Color background)
    {
        var luminance = 0.299f * background.R + 0.587f * background.G + 0.114f * background.B;
        return luminance > 0.5f ? Colors.Black : Colors.White;
    }

    private static BiomeStrip StripOf(string biomeId, float share)
    {
        var fill = BiomeStripColors.Of(biomeId);
        return new BiomeStrip(biomeId, $"{share * 100:F0}%", fill, ContrastColor(fill));
    }

    private static float? ReadPercent(string percentText) =>
        float.TryParse(percentText.TrimEnd('%'), out var percent) ? percent : null;
}
