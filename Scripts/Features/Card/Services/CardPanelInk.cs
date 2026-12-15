using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Picks the colour a card prints a line of text in from the panel texture behind that line (the banner behind
///     the rarity name, the description box behind the flavor sentence), so the text stands out from its panel
///     whatever panel the card drew. The rule is <see cref="CardInk" />; this class measures a panel once and keeps
///     the result, because a card is dressed many times from the same few panels.
/// </summary>
internal static class CardPanelInk
{
    // A panel's transparent margin shows the layer below it, so only the pixels that show the panel itself count.
    private const float OpaqueAlpha = 0.5f;

    // At most this many pixels a side are read, so a large panel texture costs no more than a small one.
    private const int SamplesPerSide = 64;

    private static readonly Color Dark = new(CardInk.DarkRed, CardInk.DarkGreen, CardInk.DarkBlue);

    // Keyed by instance id, which Godot never reuses; read and written on the main thread only.
    private static readonly Dictionary<ulong, float?> Luminances = new();

    /// <summary>
    ///     The ink for text printed over <paramref name="panel" />. A card with no panel texture, or one that cannot
    ///     be read, keeps white ink, which is how its text was printed before the ink followed the panel.
    /// </summary>
    public static Color For(Texture2D? panel)
    {
        var luminance = panel == null ? null : LuminanceOf(panel);
        return luminance.HasValue && CardInk.IsDarkOn(luminance.Value) ? Dark : Colors.White;
    }

    /// <summary>The mean relative luminance of the pixels <paramref name="panel" /> shows, or null when none.</summary>
    public static float? LuminanceOf(Texture2D panel)
    {
        var id = panel.GetInstanceId();
        if (Luminances.TryGetValue(id, out var known))
            return known;

        var measured = Measure(panel);
        Luminances[id] = measured;
        return measured;
    }

    /// <summary>Forgets every measured panel, so one test's textures never reach the next.</summary>
    public static void ResetForTesting() => Luminances.Clear();

    private static float? Measure(Texture2D panel)
    {
        var image = panel.GetImage();
        if (image == null || image.IsEmpty())
            return null;
        // A texture kept compressed in video memory reads back compressed.
        return image.IsCompressed() && image.Decompress() != Error.Ok ? null : MeanLuminance(image);
    }

    private static float? MeanLuminance(Image image)
    {
        var stepX = Math.Max(1, image.GetWidth() / SamplesPerSide);
        var stepY = Math.Max(1, image.GetHeight() / SamplesPerSide);
        double sum = 0;
        var count = 0;
        for (var y = 0; y < image.GetHeight(); y += stepY)
        {
            for (var x = 0; x < image.GetWidth(); x += stepX)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel.A < OpaqueAlpha)
                    continue;

                sum += CardInk.RelativeLuminance(pixel.R, pixel.G, pixel.B);
                count++;
            }
        }

        return count == 0 ? null : (float)(sum / count);
    }
}
