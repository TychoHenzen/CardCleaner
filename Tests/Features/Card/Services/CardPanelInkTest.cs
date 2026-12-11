using System;
using System.Collections.Generic;
using System.Linq;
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

    [AfterTest]
    public static void TearDown() => CardPanelInk.ResetForTesting();

    // E1: white ink on a white or paper description box cannot be read, so the sentence takes dark ink there.
    [TestCase("description_white")]
    [TestCase("description_paper")]
    public static void TheFlavorSentenceIsDarkOnAPaleDescriptionBox(string box)
    {
        var face = DressCommonCard("banner_gray", box, 3);

        AssertDark(face.Renderer.FlavorLabel.Modulate);
        // The banner is a dark one here, so the name keeps white ink: each line follows its own panel.
        Assertions.AssertThat(face.Renderer.NameLabel.Modulate).IsEqual(White);
    }

    // E2: white ink on the white banner is white on white (contrast 2.1), so the name takes dark ink there.
    [TestCase]
    public static void TheRarityNameIsDarkOnTheWhiteBanner()
    {
        var face = DressCommonCard("banner_white", "description_black", 3);

        Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual("Common");
        AssertDark(face.Renderer.NameLabel.Modulate);
        Assertions.AssertThat(face.Renderer.FlavorLabel.Modulate).IsEqual(White);
    }

    // Keeps: the flavor sentence stays light on a black or brown description box.
    [TestCase("description_black")]
    [TestCase("description_brown")]
    public static void TheFlavorSentenceStaysLightOnADarkDescriptionBox(string box)
    {
        var face = DressCommonCard("banner_white", box, 3);

        Assertions.AssertThat(face.Renderer.FlavorLabel.Modulate).IsEqual(White);
    }

    // Keeps: the same card shows the same rarity name and flavor sentence, whatever its panels.
    [TestCase]
    public static void TheTextIsTheSameOnPaleAndOnDarkPanels()
    {
        var pale = DressCommonCard("banner_white", "description_white", 7);
        var dark = DressCommonCard("banner_gray", "description_black", 7);

        foreach (var face in new[] { pale, dark })
        {
            Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual("Common");
            Assertions.AssertThat(face.Renderer.FlavorLabel.Text).IsEqual(FlavorText.For(new CardSignature(), 7));
        }
    }

    // E3, every panel a rarity can draw: for each banner and each description box, the ink stands out from the
    // panel's pixels as measured from its PNG.
    [TestCase]
    public static void EveryPanelOfEveryRarityGivesItsTextReadableContrast()
    {
        var face = AddFace();
        var visuals = EveryPanelCombination().ToList();

        foreach (var visual in visuals)
        {
            var template = Generate(GeneratorFor(visual), face, CardOf(visual.Rarity, 5));

            Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual(visual.Rarity.ToString());
            AssertReadable(face.Renderer.NameLabel, template.Banner.Texture!, $"{visual.Rarity} name");
            AssertReadable(face.Renderer.FlavorLabel, template.DescriptionBox.Texture!, $"{visual.Rarity} flavor");
        }

        Assertions.AssertThat(visuals.Count).IsGreater(10);
    }

    // E3, the cards a booster really deals: with the real rarity resources and many cards of each rarity, every card
    // the generator dresses reads against the panels it drew.
    [TestCase]
    public static void EveryRarityOfRealCardsReadsAtAGlance()
    {
        var face = AddFace();
        var generator = GeneratorFor(Array.ConvertAll(Enum.GetValues<CardRarity>(), RarityOf));

        foreach (var rarity in Enum.GetValues<CardRarity>())
        {
            var banners = new HashSet<ulong>();
            for (var variant = 0; variant < 40; variant++)
            {
                var template = Generate(generator, face, CardOf(rarity, variant));

                Assertions.AssertThat(face.Renderer.NameLabel.Text).IsEqual(rarity.ToString());
                AssertReadable(face.Renderer.NameLabel, template.Banner.Texture!, $"{rarity} #{variant} name");
                AssertReadable(face.Renderer.FlavorLabel, template.DescriptionBox.Texture!, $"{rarity} #{variant}");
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
    public static void ARarityCanDrawAPaleDescriptionBox(CardRarity rarity)
    {
        var pale = RarityOf(rarity).DescriptionBoxOptions.Count(box => CardInk.IsDarkOn(MeasureFromFile(box)));

        Assertions.AssertThat(pale).IsGreater(0);
    }

    private static IEnumerable<RarityVisual> EveryPanelCombination()
    {
        return Enum.GetValues<CardRarity>().Select(RarityOf).SelectMany(real => real.BannerOptions.SelectMany(
            banner => real.DescriptionBoxOptions.Select(box => new RarityVisual
            {
                Rarity = real.Rarity, BannerOptions = [banner], DescriptionBoxOptions = [box]
            })));
    }

    /// <summary>What a test hands the generator for one card: its signature and look seed.</summary>
    private readonly record struct TestCard(CardSignature Signature, int Seed);

    private static RarityVisual RarityOf(CardRarity rarity) => GD.Load<RarityVisual>($"{RarityFolder}{rarity}.tres");

    /// <summary>A Common card (zero signature) whose only banner and description box are the named panels.</summary>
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
        SignatureCardGenerator generator, CardFace face, TestCard card)
    {
        var template = new CardTemplate();
        generator.GenerateCardRenderer(face.Renderer, card.Signature, card.Seed, template);
        return template;
    }

    /// <summary>
    ///     A card of the rarity: a Common one is the zero signature, which the look seed dresses, and any other has
    ///     exactly the rarity's number of pure elements, which elements and which directions following
    ///     <paramref name="variant" />, the rest of the elements small, so each variant draws its own look.
    /// </summary>
    private static TestCard CardOf(CardRarity rarity, int variant)
    {
        if (rarity == CardRarity.Common)
            return new TestCard(new CardSignature(), variant);

        var elements = new float[8];
        for (var e = 0; e < 8; e++)
            elements[e] = 0.05f * (1 + (variant + e) % 5);
        for (var p = 0; p < (int)rarity; p++)
            elements[(variant + p * 2) % 8] = (variant >> p & 1) == 0 ? 0.95f : -0.95f;
        return new TestCard(new CardSignature(elements), variant);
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
        var luminances = new List<float>();
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel.A >= 0.5f)
                    luminances.Add(CardInk.RelativeLuminance(pixel.R, pixel.G, pixel.B));
            }
        }

        return luminances.Average();
    }
}
