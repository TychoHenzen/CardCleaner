using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>
///     How a card face is laid out: where each layer is drawn, which sides it shows on, and in which order the shader
///     gets them. <see cref="CardTemplate" /> builds its layers from this and keeps their textures.
/// </summary>
public static class CardLayerPlan
{
    /// <summary>How many gem sockets, and how many gems, a card has: four on each edge.</summary>
    public const int GemCount = 8;

    private static readonly Rect2 WholeCard = new(0f, 0f, 1f, 1f);
    private static readonly Rect2 EnergyOrb = new(0.8f, 0f, 0.2f, 0.15f);

    // The first four gems run down the right edge, the last four down the left.
    private static readonly Rect2[] GemRegions =
    [
        new(0.9f, 0.25f, 0.1f, 0.075f), new(0.9f, 0.4f, 0.1f, 0.075f),
        new(0.9f, 0.55f, 0.1f, 0.075f), new(0.9f, 0.7f, 0.1f, 0.075f),
        new(0.0f, 0.25f, 0.1f, 0.075f), new(0.0f, 0.4f, 0.1f, 0.075f),
        new(0.0f, 0.55f, 0.1f, 0.075f), new(0.0f, 0.7f, 0.1f, 0.075f)
    ];

    private static readonly LayerKind[] Edges = [LayerKind.GemSocket, LayerKind.Gem];

    private static readonly LayerKind[] Orb = [LayerKind.EnergyContainer, LayerKind.EnergyFill1, LayerKind.EnergyFill2];

    /// <summary>
    ///     The layers in the order the shader gets them: the last drawn first. The shader finds the art layer by its
    ///     index, so a layer that is hidden keeps its place and only its front flag changes.
    /// </summary>
    public static readonly IReadOnlyList<LayerRef> ShaderOrder = new[]
        {
            LayerKind.CardBase, LayerKind.Border, LayerKind.Corners, LayerKind.ImageBackground,
            LayerKind.DescriptionBox, LayerKind.Art, LayerKind.Banner, LayerKind.Symbol, LayerKind.EnergyFill1,
            LayerKind.EnergyFill2, LayerKind.EnergyContainer
        }
        .Select(kind => new LayerRef(kind))
        .Concat(Enumerable.Range(0, GemCount).Select(i => new LayerRef(LayerKind.GemSocket, i)))
        .Concat(Enumerable.Range(0, GemCount).Select(i => new LayerRef(LayerKind.Gem, i)))
        .Reverse()
        .ToArray();

    /// <summary>The kinds the signature along the card edges is drawn from: the gem sockets and the gems.</summary>
    public static IReadOnlyList<LayerKind> EdgeKinds => Edges;

    /// <summary>The kinds the energy orb is drawn from: its container and its two fills.</summary>
    public static IReadOnlyList<LayerKind> OrbKinds => Orb;

    /// <summary>Where a layer is drawn and which sides it shows on, before any is hidden.</summary>
    public static LayerSpec SpecOf(LayerRef layer) => layer.Kind switch
    {
        LayerKind.CardBase or LayerKind.Border or LayerKind.Corners => new LayerSpec(WholeCard, true, true),
        LayerKind.Art => new LayerSpec(new Rect2(0.1f, 0.1f, 0.8f, 0.35f), true, false),
        LayerKind.Symbol => new LayerSpec(new Rect2(0.2f, 0.2f, 0.6f, 0.6f), false, true),
        LayerKind.ImageBackground => new LayerSpec(new Rect2(0f, 0f, 1f, 0.5f), true, false),
        LayerKind.Banner => new LayerSpec(new Rect2(0.1f, 0.43f, 0.8f, 0.2f), true, false),
        LayerKind.DescriptionBox => new LayerSpec(new Rect2(0.015f, 0.43f, 1.01f, 0.59f), true, false),
        LayerKind.EnergyContainer or LayerKind.EnergyFill1 or LayerKind.EnergyFill2 =>
            new LayerSpec(EnergyOrb, true, false),
        _ => new LayerSpec(GemRegions[layer.Index], true, false)
    };
}
