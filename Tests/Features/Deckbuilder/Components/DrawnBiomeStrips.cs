using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Puts a biome distribution preview in a viewport, gives it a split and reads back what it drew, shared by the
/// preview's tests (#734).
/// </summary>
public static class DrawnBiomeStrips
{
    public const float ViewportWidth = 400f;
    private const int SettleFrames = 2;

    /// <summary>One biome's strip as drawn, with its name and percentage labels and their text colors.</summary>
    public sealed record Strip(
        string Name, string Percent, Color Color, float Width, Color NameTextColor, Color PercentTextColor);

    /// <summary>The strips the preview draws for the split, in the order it draws them.</summary>
    public static async Task<List<Strip>> Draw(Dictionary<string, float> split)
    {
        var viewport = AutoFree(new SubViewport { Size = new Vector2I((int)ViewportWidth, 300) })!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(viewport);
        var preview = new BiomeDistributionPreview();
        preview.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        viewport.AddChild(preview);
        await BoundedWait.ProcessFrames(SettleFrames);

        preview.UpdateDistribution(split);

        var container = preview.GetChildren().OfType<Control>().Single(child => child.GetChildCount() > 0);
        // Each biome adds its strip, then its name label, then its percentage label.
        return container.GetChildren().Chunk(3).Select(triple => ReadStrip((ColorRect)triple[0],
            (Label)triple[1], (Label)triple[2])).ToList();
    }

    private static Strip ReadStrip(ColorRect strip, Label name, Label percent) => new(name.Text, percent.Text,
        strip.Color, strip.Size.X, name.GetThemeColor("font_color"), percent.GetThemeColor("font_color"));
}
