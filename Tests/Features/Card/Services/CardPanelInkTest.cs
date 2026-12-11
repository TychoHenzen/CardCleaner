using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using Godot;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>
///     The text on a card stands out from the panel printed behind it: dark ink on a pale panel, white ink on a dark
///     one. The suite dresses the real <c>CardFace</c> scene from the real rarity resources and measures each panel's
///     pixels from the PNG itself, apart from the code that picks the ink.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CardPanelInkTest
{
    private const string PanelFolder = "res://Assets/Graphics/CardSorted/";
    private const string RarityFolder = "res://Assets/CardRarity/";

    // The contrast the web accessibility guidelines ask of body text.
    private const float ReadableContrast = 4.5f;

    private static readonly Color White = Colors.White;

    [BeforeTest]
    public void Setup() => CardPanelInk.ResetForTesting();

    // E1: the flavor sentence is dark on a white or paper description box.
    [TestCase("description_white")]
    [TestCase("description_paper")]
    public void TheFlavorSentenceIsDarkOnAPaleDescriptionBox(string box)
    {
        var face = DressCommonCard("banner_gray", box, 3);

        AssertDark(face.Renderer.FlavorLabel.Modulate);
        // The banner is a dark one here, so the name keeps white ink: each line follows its own panel.
        Assertions.AssertThat(face.Renderer.NameLabel.Modulate).IsEqual(White);
    }

    // E2: the rarity name is dark on the white banner.
    [TestCase]
    public void TheRarityNameIsDarkOnTheWhiteBanner()
    {
        var face = DressCommonCard("banner_white", "description_black", 3);

        Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual("Common");
        AssertDark(face.Renderer.NameLabel.Modulate);
        Assertions.AssertThat(face.Renderer.FlavorLabel.Modulate).IsEqual(White);
    }

    // Keeps: the flavor sentence stays light on a black or brown description box.
    [TestCase("description_black")]
    [TestCase("description_brown")]
    public void TheFlavorSentenceStaysLightOnADarkDescriptionBox(string box)
    {
        var face = DressCommonCard("banner_white", box, 3);

        Assertions.AssertThat(face.Renderer.FlavorLabel.Modulate).IsEqual(White);
    }

    // Keeps: the same card shows the same rarity name and flavor sentence, whatever its panels.
    [TestCase]
    public void TheTextIsTheSameOnPaleAndOnDarkPanels()
    {
        var pale = DressCommonCard("banner_white", "description_white", 7);
        var dark = DressCommonCard("banner_gray", "description_black", 7);

        Assertions.AssertThat(pale.Renderer.NameLabel.Text).IsEqual("Common");
        Assertions.AssertThat(dark.Renderer.NameLabel.Text).IsEqual("Common");
        Assertions.AssertThat(pale.Renderer.FlavorLabel.Text).IsEqual(FlavorText.For(new CardSignature(), 7));
        Assertions.AssertThat(dark.Renderer.FlavorLabel.Text).IsEqual(FlavorText.For(new CardSignature(), 7));
    }

    // E3, every panel a rarity can draw: for each banner and each description box, the ink stands out from the
    // panel's pixels as measured from its PNG.
    [TestCase]
    public void EveryPanelOfEveryRarityGivesItsTextReadableContrast()
    {
        var face = AddFace();
        var checkedPanels = 0;
        foreach (var rarity in Enum.GetValues<CardRarity>())
        {
            var real = RarityOf(rarity);
            Assertions.AssertThat(real.BannerOptions.Length).OverrideFailureMessage($"{rarity}: no banner").IsGreater(0);
            Assertions.AssertThat(real.DescriptionBoxOptions.Length).OverrideFailureMessage($"{rarity}: no box")
                .IsGreater(0);

            foreach (var banner in real.BannerOptions)
            {
                foreach (var box in real.DescriptionBoxOptions)
                {
                    var visual = new RarityVisual
                    {
                        Rarity = rarity, BannerOptions = [banner], DescriptionBoxOptions = [box]
                    };
                    var template = Generate(GeneratorFor(visual), face, SignatureOf(rarity, 0), 5);

                    Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual(rarity.ToString());
                    AssertReadable(face.Renderer.NameLabel, template.Banner.Texture!, $"{rarity} name");
                    AssertReadable(face.Renderer.FlavorLabel, template.DescriptionBox.Texture!, $"{rarity} flavor");
                    checkedPanels += 2;
                }
            }
        }

        Assertions.AssertThat(checkedPanels).IsGreater(20);
    }

    // E3, the cards a booster really deals: with the real rarity resources and many signatures of each rarity, every
    // card the generator dresses reads against the panels it drew.
    [TestCase]
    public void EveryRarityOfRealCardsReadsAtAGlance()
    {
        var face = AddFace();
        var generator = GeneratorFor(Array.ConvertAll(Enum.GetValues<CardRarity>(), RarityOf));

        foreach (var rarity in Enum.GetValues<CardRarity>())
        {
            var banners = new HashSet<ulong>();
            for (var i = 0; i < 40; i++)
            {
                var template = Generate(generator, face, SignatureOf(rarity, i), i);

                Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual(rarity.ToString());
                AssertReadable(face.Renderer.NameLabel, template.Banner.Texture!, $"{rarity} #{i} name");
                AssertReadable(face.Renderer.FlavorLabel, template.DescriptionBox.Texture!, $"{rarity} #{i} flavor");
                banners.Add(template.Banner.Texture!.GetInstanceId());
            }

            // A rarity with several banners shows more than one of them, so the sample is not one panel.
            if (RarityOf(rarity).BannerOptions.Length > 1)
                Assertions.AssertThat(banners.Count).OverrideFailureMessage($"{rarity} drew one banner").IsGreater(1);
        }
    }

    // The cards the owner saw with unreadable text can draw a pale description box: Common, Uncommon and Epic do.
    [TestCase(CardRarity.Common)]
    [TestCase(CardRarity.Uncommon)]
    [TestCase(CardRarity.Epic)]
    public void ARarityCanDrawAPaleDescriptionBox(CardRarity rarity)
    {
        var pale = 0;
        foreach (var box in RarityOf(rarity).DescriptionBoxOptions)
            pale += CardInk.IsDarkOn(MeasureFromFile(box)) ? 1 : 0;

        Assertions.AssertThat(pale).IsGreater(0);
    }

    [TestCase]
    public void ACardWithoutAPanelKeepsWhiteInk()
    {
        Assertions.AssertThat(CardPanelInk.For(null)).IsEqual(White);
    }

    [TestCase]
    public void ATransparentPanelKeepsWhiteInk()
    {
        var image = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
        image.Fill(new Color(1f, 1f, 1f, 0f));

        Assertions.AssertThat(CardPanelInk.For(ImageTexture.CreateFromImage(image))).IsEqual(White);
    }

    // The transparent margin of a panel texture shows the layer below it, so it does not count as the panel.
    [TestCase]
    public void OnlyThePixelsAPanelShowsCountTowardItsBrightness()
    {
        var image = Image.CreateEmpty(8, 8, false, Image.Format.Rgba8);
        image.Fill(new Color(1f, 1f, 1f, 0f));
        for (var y = 2; y < 6; y++)
        {
            for (var x = 2; x < 6; x++)
                image.SetPixel(x, y, new Color(0.02f, 0.02f, 0.02f));
        }

        Assertions.AssertThat(CardPanelInk.For(ImageTexture.CreateFromImage(image))).IsEqual(White);
    }

    [TestCase]
    public void ALargePanelIsJudgedByItsBrightness()
    {
        var image = Image.CreateEmpty(1024, 1024, false, Image.Format.Rgba8);
        image.Fill(new Color(0.95f, 0.93f, 0.85f));

        AssertDark(CardPanelInk.For(ImageTexture.CreateFromImage(image)));
    }

    [TestCase]
    public void APanelIsMeasuredOnceAndKeepsItsMeasure()
    {
        var panel = ImageTexture.CreateFromImage(SolidImage(new Color(0.95f, 0.95f, 0.95f)));

        var first = CardPanelInk.LuminanceOf(panel);
        // The panels are never edited in play, so the measure is kept even if the pixels change underneath.
        panel.Update(SolidImage(Colors.Black));

        Assertions.AssertThat(first).IsNotNull();
        Assertions.AssertThat(CardPanelInk.LuminanceOf(panel)!.Value).IsEqual(first!.Value);
    }

    private static Image SolidImage(Color color)
    {
        var image = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8);
        image.Fill(color);
        return image;
    }

    private static RarityVisual RarityOf(CardRarity rarity) => GD.Load<RarityVisual>($"{RarityFolder}{rarity}.tres");

    /// <summary>A Common card (the zero signature) whose only banner and description box are the named panels.</summary>
    private static CardFace DressCommonCard(string banner, string box, int lookSeed)
    {
        var visual = new RarityVisual
        {
            Rarity = CardRarity.Common,
            BannerOptions = [GD.Load<Texture2D>($"{PanelFolder}CardBanner/{banner}.png")],
            DescriptionBoxOptions = [GD.Load<Texture2D>($"{PanelFolder}CardDescriptionBackground/{box}.png")]
        };
        var face = AddFace();
        face.Dress(GeneratorFor(visual), new CardSignature(), lookSeed);
        return face;
    }

    private static CardFace AddFace()
    {
        return Assertions.AddNode(GD.Load<PackedScene>(CardFace.ScenePath).Instantiate<CardFace>());
    }

    private static SignatureCardGenerator GeneratorFor(params RarityVisual[] visuals)
    {
        return new SignatureCardGenerator(visuals, [], []);
    }

    private static CardTemplate Generate(
        SignatureCardGenerator generator, CardFace face, CardSignature signature, int seed)
    {
        var template = new CardTemplate();
        generator.GenerateCardRenderer(face.Renderer, signature, seed, template);
        return template;
    }

    /// <summary>
    ///     A signature of exactly the rarity's number of pure elements, which elements and which directions following
    ///     <paramref name="variant" />, the rest of the elements small, so each variant draws its own look.
    /// </summary>
    private static CardSignature SignatureOf(CardRarity rarity, int variant)
    {
        var elements = new float[8];
        var pure = (int)rarity;
        for (var e = 0; e < 8; e++)
            elements[e] = 0.05f * (1 + (variant + e) % 5);
        for (var p = 0; p < pure; p++)
            elements[(variant + p * 2) % 8] = (variant >> p & 1) == 0 ? 0.95f : -0.95f;
        return new CardSignature(elements);
    }

    private static void AssertReadable(Label3D label, Texture2D panel, string what)
    {
        var ink = label.Modulate;
        var contrast = CardInk.Contrast(CardInk.RelativeLuminance(ink.R, ink.G, ink.B), MeasureFromFile(panel));

        Assertions.AssertThat(contrast)
            .OverrideFailureMessage($"{what} on {panel.ResourcePath} has contrast {contrast:0.0}, ink {ink}")
            .IsGreater(ReadableContrast);
    }

    private static void AssertDark(Color ink)
    {
        Assertions.AssertThat(CardInk.RelativeLuminance(ink.R, ink.G, ink.B))
            .OverrideFailureMessage($"ink {ink} is not dark")
            .IsLess(0.05f);
    }

    /// <summary>The mean relative luminance of the pixels a PNG shows, read from the file at full size.</summary>
    private static float MeasureFromFile(Texture2D panel)
    {
        var image = Image.LoadFromFile(ProjectSettings.GlobalizePath(panel.ResourcePath));
        double sum = 0;
        var count = 0;
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel.A < 0.5f)
                    continue;

                sum += CardInk.RelativeLuminance(pixel.R, pixel.G, pixel.B);
                count++;
            }
        }

        return (float)(sum / count);
    }
}
