using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Tests.Features.Card.Models;

[TestSuite]
public class CardInkTest
{
    // The mean relative luminance of panel textures the five rarities draw, measured from the PNGs in
    // Assets/Graphics/CardSorted (the opaque pixels of each).
    private const float WhiteDescription = 0.716f;
    private const float PaperDescription = 0.405f;
    private const float WhiteBanner = 0.459f;
    private const float YellowBanner = 0.323f;
    private const float BrownDescription = 0.143f;
    private const float PurpleBanner = 0.132f;
    private const float GrayBanner = 0.090f;
    private const float BlackDescription = 0.025f;

    // The contrast the web accessibility guidelines ask of body text.
    private const float ReadableContrast = 4.5f;

    [TestCase]
    public static void TextOnAWhiteOrPaperDescriptionBoxAndOnTheWhiteBannerIsDark()
    {
        AssertThat(CardInk.IsDarkOn(WhiteDescription)).IsTrue();
        AssertThat(CardInk.IsDarkOn(PaperDescription)).IsTrue();
        AssertThat(CardInk.IsDarkOn(WhiteBanner)).IsTrue();
    }

    [TestCase]
    public static void TextOnABlackOrBrownDescriptionBoxAndOnADarkBannerStaysLight()
    {
        AssertThat(CardInk.IsDarkOn(BlackDescription)).IsFalse();
        AssertThat(CardInk.IsDarkOn(BrownDescription)).IsFalse();
        AssertThat(CardInk.IsDarkOn(GrayBanner)).IsFalse();
        AssertThat(CardInk.IsDarkOn(PurpleBanner)).IsFalse();
    }

    [TestCase]
    public static void TextOnTheYellowBannerIsDarkBecauseWhiteOnYellowDoesNotStandOut()
    {
        AssertThat(CardInk.IsDarkOn(YellowBanner)).IsTrue();
        AssertThat(CardInk.Contrast(CardInk.LightLuminance, YellowBanner)).IsLess(3f);
    }

    [TestCase]
    public static void EveryPanelTheCardsDrawGivesItsInkReadableContrast()
    {
        var panels = new[]
        {
            WhiteDescription, PaperDescription, WhiteBanner, YellowBanner, BrownDescription, PurpleBanner, GrayBanner,
            BlackDescription
        };
        foreach (var panel in panels)
        {
            var ink = CardInk.IsDarkOn(panel) ? CardInk.DarkLuminance : CardInk.LightLuminance;
            AssertThat(CardInk.Contrast(ink, panel))
                .OverrideFailureMessage($"panel {panel}").IsGreater(ReadableContrast);
        }
    }

    [TestCase]
    public static void TheChosenInkIsTheOneWithTheGreaterContrastAndAPaleningPanelNeverTurnsLightAgain()
    {
        var wasDark = false;
        for (var panel = 0f; panel <= 1f; panel += 0.01f)
        {
            var isDark = CardInk.IsDarkOn(panel);
            var darkIsBetter = CardInk.Contrast(CardInk.DarkLuminance, panel) > CardInk.Contrast(1f, panel);

            AssertThat(isDark).OverrideFailureMessage($"panel {panel}").IsEqual(darkIsBetter);
            AssertThat(wasDark && !isDark).OverrideFailureMessage($"panel {panel}").IsFalse();
            wasDark = isDark;
        }
    }

    [TestCase]
    public static void LuminanceSpansBlackToWhiteAndTheDarkInkIsNearBlack()
    {
        AssertThat(CardInk.RelativeLuminance(0f, 0f, 0f)).IsEqual(0f);
        AssertThat(CardInk.RelativeLuminance(1f, 1f, 1f)).IsEqualApprox(1f, 0.001f);
        AssertThat(CardInk.Contrast(1f, 0f)).IsEqualApprox(21f, 0.001f);
        AssertThat(CardInk.DarkLuminance).IsLess(0.02f);
    }
}
