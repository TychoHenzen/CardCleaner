using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using Godot;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>How <see cref="CardPanelInk" /> reads a panel texture: which pixels count and when it gives up.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CardPanelInkMeasureTest
{
    private static readonly Color White = Colors.White;
    private static readonly Color Dark = new(CardInk.DarkRed, CardInk.DarkGreen, CardInk.DarkBlue);

    [AfterTest]
    public static void TearDown() => CardPanelInk.ResetForTesting();

    [TestCase]
    public static void ACardWithoutAPanelKeepsWhiteInk()
    {
        Assertions.AssertThat(CardPanelInk.For(null)).IsEqual(White);
    }

    [TestCase]
    public static void ATransparentPanelKeepsWhiteInk()
    {
        Assertions.AssertThat(CardPanelInk.For(Texture(Solid(new Color(1f, 1f, 1f, 0f), 4)))).IsEqual(White);
    }

    // The transparent margin of a panel texture shows the layer below it, so it does not count as the panel.
    [TestCase]
    public static void OnlyThePixelsAPanelShowsCountTowardItsBrightness()
    {
        var image = Solid(new Color(1f, 1f, 1f, 0f), 8);
        for (var y = 2; y < 6; y++)
        {
            for (var x = 2; x < 6; x++)
                image.SetPixel(x, y, new Color(0.02f, 0.02f, 0.02f));
        }

        Assertions.AssertThat(CardPanelInk.For(Texture(image))).IsEqual(White);
    }

    [TestCase]
    public static void APalePanelGivesDarkInkAndALargeOneCostsNoMore()
    {
        Assertions.AssertThat(CardPanelInk.For(Texture(Solid(new Color(0.95f, 0.93f, 0.85f), 2)))).IsEqual(Dark);
        Assertions.AssertThat(CardPanelInk.For(Texture(Solid(new Color(0.95f, 0.93f, 0.85f), 1024)))).IsEqual(Dark);
    }

    [TestCase]
    public static void APanelIsMeasuredOnceAndKeepsItsMeasure()
    {
        var panel = Texture(Solid(new Color(0.95f, 0.95f, 0.95f), 2));

        var first = CardPanelInk.LuminanceOf(panel);
        // The panels are never edited in play, so the measure is kept even if the pixels change underneath.
        panel.Update(Solid(Colors.Black, 2));

        Assertions.AssertThat(first).IsNotNull();
        Assertions.AssertThat(CardPanelInk.LuminanceOf(panel)!.Value).IsEqual(first!.Value);
    }

    private static Image Solid(Color color, int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(color);
        return image;
    }

    private static ImageTexture Texture(Image image) => ImageTexture.CreateFromImage(image);
}
