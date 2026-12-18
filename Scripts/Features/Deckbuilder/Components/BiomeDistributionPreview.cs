using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Full-screen visual preview showing estimated biome distribution as vertical strips.
/// Each biome gets a strip with width proportional to its percentage.
/// </summary>
public partial class BiomeDistributionPreview : Control
{
    private const int LabelFontSize = 12;
    private const int PercentageFontSize = 14;

    private readonly List<ColorRect> _strips = new();
    private readonly List<Label> _nameLabels = new();
    private readonly List<Label> _percentLabels = new();
    private readonly List<BiomeStrip> _stripData = new();
    private Label? _titleLabel;
    private Label? _emptyLabel;
    private Control? _stripsContainer;

    public override void _Ready()
    {
        // Title at the top
        _titleLabel = new Label
        {
            Text = "Biome Distribution Preview",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _titleLabel.AddThemeColorOverride("font_color", Colors.White);
        _titleLabel.AddThemeFontSizeOverride("font_size", 16);
        _titleLabel.SetAnchorsPreset(LayoutPreset.TopWide);
        _titleLabel.OffsetBottom = 30;
        AddChild(_titleLabel);

        // Empty state label (centered)
        _emptyLabel = new Label
        {
            Text = "Place cards to see biome distribution",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visible = true
        };
        _emptyLabel.AddThemeColorOverride("font_color", new Color(0.7f, 0.7f, 0.7f));
        _emptyLabel.AddThemeFontSizeOverride("font_size", 14);
        _emptyLabel.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_emptyLabel);

        // Container for strips (fills most of the screen)
        _stripsContainer = new Control();
        _stripsContainer.SetAnchorsPreset(LayoutPreset.FullRect);
        _stripsContainer.OffsetTop = 35;
        _stripsContainer.OffsetBottom = -30;
        AddChild(_stripsContainer);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            // Re-layout strips when container resizes
            RelayoutStrips();
        }
    }

    /// <summary>
    /// Updates the preview with new biome distribution data.
    /// </summary>
    /// <param name="distribution">Dictionary of biome IDs to percentages (0-1)</param>
    public void UpdateDistribution(Dictionary<string, float> distribution)
    {
        var hasData = BiomeStripLayout.HasData(distribution);

        if (_emptyLabel != null)
            _emptyLabel.Visible = !hasData;

        if (_titleLabel != null)
            _titleLabel.Visible = hasData;

        ClearStrips();

        if (!hasData || _stripsContainer == null) return;

        foreach (var strip in BiomeStripLayout.Strips(distribution))
            AddBiomeStrip(_stripsContainer, strip);

        RelayoutStrips();
    }

    private void ClearStrips()
    {
        foreach (var strip in _strips) strip.QueueFree();
        foreach (var label in _nameLabels) label.QueueFree();
        foreach (var label in _percentLabels) label.QueueFree();
        _strips.Clear();
        _nameLabels.Clear();
        _percentLabels.Clear();
        _stripData.Clear();
    }

    private void AddBiomeStrip(Control container, BiomeStrip data)
    {
        var strip = new ColorRect { Color = data.Fill };
        container.AddChild(strip);
        _strips.Add(strip);
        _stripData.Add(data);

        var nameLabel = new Label
        {
            Text = data.BiomeId,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };
        nameLabel.AddThemeColorOverride("font_color", data.TextColor);
        nameLabel.AddThemeFontSizeOverride("font_size", LabelFontSize);
        container.AddChild(nameLabel);
        _nameLabels.Add(nameLabel);

        var percentLabel = new Label
        {
            Text = data.PercentText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        percentLabel.AddThemeColorOverride("font_color", data.TextColor);
        percentLabel.AddThemeFontSizeOverride("font_size", PercentageFontSize);
        container.AddChild(percentLabel);
        _percentLabels.Add(percentLabel);
    }

    private void RelayoutStrips()
    {
        if (_stripsContainer == null) return;

        var bounds = BiomeStripLayout.Layout(_stripData, _stripsContainer.Size);
        for (var i = 0; i < bounds.Count; i++)
        {
            ApplyBounds(_strips[i], bounds[i].Strip);
            ApplyBounds(_nameLabels[i], bounds[i].Name);
            ApplyBounds(_percentLabels[i], bounds[i].Percent);
        }
    }

    private static void ApplyBounds(Control control, Rect2 bounds)
    {
        control.Position = bounds.Position;
        control.Size = bounds.Size;
    }

    /// <summary>
    /// Clears the preview to empty state.
    /// </summary>
    public void Clear()
    {
        UpdateDistribution(new Dictionary<string, float>());
    }
}
