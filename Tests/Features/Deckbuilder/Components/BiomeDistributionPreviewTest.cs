using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The biome preview draws one strip for each biome of the split it is given, as wide as the biome's share, with the
/// biome's name and percentage on it. Water, cave, volcanic and magical strips drew the same magenta stand-in; each of
/// the ten biomes the game ships draws a colour of its own now (#734).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomeDistributionPreviewTest
{
    private const float ViewportWidth = 400f;
    private const int SettleFrames = 2;

    [TestCase]
    public static async Task WaterCaveVolcanicAndMagicalEachDrawAColorOfTheirOwn()
    {
        var split = new Dictionary<string, float>
        {
            { "water", 0.25f }, { "cave", 0.25f }, { "volcanic", 0.25f }, { "magical", 0.25f }
        };

        var strips = await DrawnStrips(split);

        AssertThat(strips.Select(strip => strip.Name).ToArray())
            .ContainsExactlyInAnyOrder("water", "cave", "volcanic", "magical");
        AssertThat(strips.Select(strip => strip.Percent).Distinct().ToArray()).ContainsExactly("25%");
        foreach (var strip in strips)
            AssertThat(strip.Width).OverrideFailureMessage($"{strip.Name} is not a quarter wide")
                .IsEqualApprox(ViewportWidth / 4, 1f);
        AssertThat(strips.Select(strip => strip.Color).Distinct().Count()).IsEqual(4);
        AssertThat(strips.Any(strip => strip.Color == Colors.Magenta)).IsFalse();
    }

    [TestCase]
    public static async Task EachOfTheTenShippedBiomesDrawsADifferentColorAndNoneIsMagenta()
    {
        string[] shipped =
        [
            "plains", "forest", "desert", "tundra", "mountains", "swamp", "water", "cave", "volcanic", "magical"
        ];

        var strips = await DrawnStrips(shipped.ToDictionary(id => id, _ => 0.1f));

        AssertThat(strips.Count).IsEqual(10);
        AssertThat(strips.Select(strip => strip.Color).Distinct().Count()).IsEqual(10);
        AssertThat(strips.Any(strip => strip.Color == Colors.Magenta)).IsFalse();
    }

    [TestCase]
    public static async Task AnOlderBiomeKeepsItsColorItsWidthAndItsLabelsWithTheContrastingTextColor()
    {
        var split = new Dictionary<string, float> { { "plains", 0.5f }, { "desert", 0.3f }, { "forest", 0.2f } };

        var strips = await DrawnStrips(split);

        // Largest share first, as before: width is the share of the container, whose width is the viewport's.
        AssertThat(strips.Select(strip => strip.Name).ToArray()).ContainsExactly("plains", "desert", "forest");
        AssertThat(strips.Select(strip => strip.Percent).ToArray()).ContainsExactly("50%", "30%", "20%");
        AssertThat(strips.Select(strip => strip.Color).ToArray()).ContainsExactly(
            new Color(0.3f, 0.8f, 0.3f), new Color(0.9f, 0.8f, 0.4f), new Color(0.1f, 0.5f, 0.1f));
        AssertThat(strips[0].Width).IsEqualApprox(ViewportWidth * 0.5f, 1f);
        AssertThat(strips[1].Width).IsEqualApprox(ViewportWidth * 0.3f, 1f);
        AssertThat(strips[2].Width).IsEqualApprox(ViewportWidth * 0.2f, 1f);
        // Light strips take black text, the dark forest strip takes white, on the name and on the percentage.
        AssertThat(strips.Select(strip => strip.NameTextColor).ToArray())
            .ContainsExactly(Colors.Black, Colors.Black, Colors.White);
        AssertThat(strips.Select(strip => strip.PercentTextColor).ToArray())
            .ContainsExactly(Colors.Black, Colors.Black, Colors.White);
    }

    /// <summary>Puts a preview in a viewport, gives it the split and reads what it drew, in the order it drew.</summary>
    private static async Task<List<DrawnStrip>> DrawnStrips(Dictionary<string, float> split)
    {
        var viewport = AutoFree(new SubViewport { Size = new Vector2I((int)ViewportWidth, 300) })!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(viewport);
        var preview = new BiomeDistributionPreview();
        preview.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        viewport.AddChild(preview);
        await BoundedWait.ProcessFrames(SettleFrames);

        preview.UpdateDistribution(split);

        var container = preview.GetChildren().OfType<Control>().Single(child => child.GetChildCount() > 0);
        var drawn = new List<DrawnStrip>();
        // Each biome adds its strip, then its name label, then its percentage label.
        foreach (var triple in container.GetChildren().Chunk(3))
        {
            var strip = (ColorRect)triple[0];
            var name = (Label)triple[1];
            var percent = (Label)triple[2];
            drawn.Add(new DrawnStrip(name.Text, percent.Text, strip.Color, strip.Size.X,
                name.GetThemeColor("font_color"), percent.GetThemeColor("font_color")));
        }

        return drawn;
    }

    private sealed record DrawnStrip(
        string Name, string Percent, Color Color, float Width, Color NameTextColor, Color PercentTextColor);
}
