using System;

namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>
///     The ink a card prints its text in, chosen by the panel behind the text: dark ink on a pale panel such as the
///     white or paper description box, white ink on a dark one such as black or brown. Godot-free; the Godot side
///     (<c>CardPanelInk</c>) measures a panel's brightness and turns the choice into a colour.
/// </summary>
public static class CardInk
{
    // A near-black with a slight warmth, so it sits well on paper. The look decides these values, not a requirement.
    public const float DarkRed = 0.07f;
    public const float DarkGreen = 0.06f;
    public const float DarkBlue = 0.05f;

    /// <summary>The relative luminance of the white ink.</summary>
    public const float LightLuminance = 1f;

    /// <summary>The relative luminance of the dark ink.</summary>
    public static readonly float DarkLuminance = RelativeLuminance(DarkRed, DarkGreen, DarkBlue);

    /// <summary>
    ///     True when dark ink stands out from a panel of <paramref name="panelLuminance" /> better than white ink
    ///     does. The two inks tie at a panel luminance of about 0.19, so a mid grey panel takes whichever one has the
    ///     greater contrast, and a panel of any hue is judged by its brightness alone.
    /// </summary>
    public static bool IsDarkOn(float panelLuminance)
    {
        return Contrast(DarkLuminance, panelLuminance) > Contrast(LightLuminance, panelLuminance);
    }

    /// <summary>The contrast ratio of two relative luminances, from 1 (identical) to 21 (black on white).</summary>
    public static float Contrast(float first, float second)
    {
        var lighter = MathF.Max(first, second);
        var darker = MathF.Min(first, second);
        return (lighter + 0.05f) / (darker + 0.05f);
    }

    /// <summary>
    ///     The relative luminance (0 black, 1 white) of a colour given as sRGB channels from 0 to 1, as the web
    ///     accessibility guidelines define it.
    /// </summary>
    public static float RelativeLuminance(float red, float green, float blue)
    {
        return 0.2126f * ToLinear(red) + 0.7152f * ToLinear(green) + 0.0722f * ToLinear(blue);
    }

    private static float ToLinear(float channel)
    {
        return channel <= 0.04045f ? channel / 12.92f : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);
    }
}
