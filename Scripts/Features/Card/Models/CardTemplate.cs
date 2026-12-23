using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Resources;

namespace CardCleaner.Scripts.Features.Card.Models;

public partial class CardTemplate : PinnedResource
{
    public LayerData CardBase { get; } = Layer(LayerKind.CardBase);
    public LayerData Border { get; } = Layer(LayerKind.Border);
    public LayerData Corners { get; } = Layer(LayerKind.Corners);
    public LayerData Art { get; } = Layer(LayerKind.Art);
    public LayerData Symbol { get; } = Layer(LayerKind.Symbol);
    public LayerData ImageBackground { get; } = Layer(LayerKind.ImageBackground);
    public LayerData Banner { get; } = Layer(LayerKind.Banner);
    public LayerData DescriptionBox { get; } = Layer(LayerKind.DescriptionBox);
    public LayerData EnergyContainer { get; } = Layer(LayerKind.EnergyContainer);
    public LayerData EnergyFill1 { get; } = Layer(LayerKind.EnergyFill1);
    public LayerData EnergyFill2 { get; } = Layer(LayerKind.EnergyFill2);

    public LayerData[] GemSockets { get; } = GemLayers(LayerKind.GemSocket);

    public LayerData[] Gems { get; } = GemLayers(LayerKind.Gem);

    private static LayerData Layer(LayerKind kind, int index = 0)
    {
        var spec = CardLayerPlan.SpecOf(new LayerRef(kind, index));
        return new LayerData
        {
            Region = spec.Region, RenderOnFront = spec.RenderOnFront, RenderOnBack = spec.RenderOnBack
        };
    }

    private static LayerData[] GemLayers(LayerKind kind) =>
        Enumerable.Range(0, CardLayerPlan.GemCount).Select(index => Layer(kind, index)).ToArray();

    /// <summary>
    ///     Shows or hides the signature along the card edges: the gem sockets and the gems themselves.
    ///     The layers keep their textures so the shader's layer arrays stay aligned; only their front flag changes.
    /// </summary>
    public void SetSignatureEdgesVisible(bool visible) => SetFront(CardLayerPlan.EdgeKinds, visible);

    /// <summary>
    ///     Shows or hides the energy orb. The layers keep their textures so the shader's layer arrays stay aligned;
    ///     only their front flag changes.
    /// </summary>
    public void SetEnergyOrbVisible(bool visible) => SetFront(CardLayerPlan.OrbKinds, visible);

    public LayerData[] GatherAllLayers() => CardLayerPlan.ShaderOrder.Select(Find).ToArray();

    private void SetFront(IEnumerable<LayerKind> kinds, bool visible)
    {
        foreach (var layer in CardLayerPlan.ShaderOrder.Where(layer => kinds.Contains(layer.Kind)).Select(Find))
            layer.RenderOnFront = visible;
    }

    private LayerData Find(LayerRef layer) => layer.Kind switch
    {
        LayerKind.CardBase => CardBase,
        LayerKind.Border => Border,
        LayerKind.Corners => Corners,
        LayerKind.ImageBackground => ImageBackground,
        LayerKind.DescriptionBox => DescriptionBox,
        LayerKind.Art => Art,
        LayerKind.Banner => Banner,
        LayerKind.Symbol => Symbol,
        LayerKind.EnergyFill1 => EnergyFill1,
        LayerKind.EnergyFill2 => EnergyFill2,
        LayerKind.EnergyContainer => EnergyContainer,
        LayerKind.GemSocket => GemSockets[layer.Index],
        _ => Gems[layer.Index]
    };
}
