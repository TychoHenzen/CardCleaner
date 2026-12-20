using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Dresses a card from the look <see cref="CardLookPlanner" /> decides for its signature: it puts the chosen
///     textures on the layers, the gem emissions on the renderer and the art effects on the material.
/// </summary>
[Service(typeof(ICardGenerator))]
internal sealed class SignatureCardGenerator : ICardGenerator, ICardLookCatalog
{
    private readonly BaseCardType[] _baseTypes;
    private readonly GemVisual[] _gemVisuals;
    private readonly RarityVisual[] _rarityVisuals;

    public SignatureCardGenerator(RarityVisual[] rarityVisuals, BaseCardType[] baseTypes, GemVisual[] gemVisuals)
    {
        _rarityVisuals = rarityVisuals;
        _baseTypes = baseTypes;
        _gemVisuals = gemVisuals;
    }

    public int BaseTypeCount => _baseTypes.Length;

    public ulong SignatureSeed(CardSignature signature) => CardSignatureHash.Of(signature);

    public IRandom RandomFor(ulong seed) => RandomSources.Create(seed);

    public int[]? RarityOptionCounts(CardRarity rarity)
    {
        var visuals = _rarityVisuals.FirstOrDefault(rv => rv.Rarity == rarity);
        return visuals == null ? null : CountsOf(RarityOptions(visuals));
    }

    public int[] BaseOptionCounts(int index) => CountsOf(BaseOptions(_baseTypes[index]));

    public float? BaseTypeMatchWeight(int index, CardSignature signature)
    {
        var baseType = _baseTypes[index];
        return baseType.CanMatch(signature) ? baseType.CalculateMatchWeight(signature) : null;
    }

    public void GenerateCardRenderer(
        CardShaderRenderer renderer,
        CardSignature signature,
        int? lookSeed,
        CardTemplate cardTemplate)
    {
        // A provider whose exports are unset registers null arrays; the generator then leaves the card as it was.
        if (_rarityVisuals == null || _baseTypes == null || _gemVisuals == null)
            return;

        var plan = CardLookPlanner.Plan(signature, lookSeed, this);

        var rarityVisuals = _rarityVisuals.FirstOrDefault(rv => rv.Rarity == plan.Rarity);
        if (rarityVisuals != null && plan.RarityPicks != null)
            Apply(RarityLayers(cardTemplate), RarityOptions(rarityVisuals), plan.RarityPicks);
        if (plan.BasePicks != null)
            Apply(BaseLayers(cardTemplate), BaseOptions(_baseTypes[plan.BaseType]), plan.BasePicks);

        AssignGems(renderer, cardTemplate, plan.Gems);

        cardTemplate.SetSignatureEdgesVisible(plan.Magical);
        cardTemplate.SetEnergyOrbVisible(plan.Magical);

        ShowArtEffects(renderer, plan.ArtEffects, CardEffectSeed.Of(signature, plan.Look), cardTemplate.Art.Texture);

        Print(renderer.NameLabel, plan.RarityName, cardTemplate.Banner.Texture);
        // The flavor sentence is seeded like the look, so it needs no saved data of its own.
        Print(renderer.FlavorLabel, FlavorText.For(signature, plan.Look), cardTemplate.DescriptionBox.Texture);
    }

    // Each line is printed in the ink that stands out from the panel behind it, whichever panel the card drew.
    private static void Print(Label3D label, string text, Texture2D? panel)
    {
        label.Text = text;
        label.Modulate = CardPanelInk.For(panel);
    }

    private static int[] CountsOf(Texture2D[][] options) => options.Select(layer => layer?.Length ?? 0).ToArray();

    private static void Apply(LayerData[] layers, Texture2D[][] options, int?[] picks)
    {
        for (var i = 0; i < layers.Length; i++)
        {
            if (picks[i] is { } pick)
                layers[i].Texture = options[i][pick];
        }
    }

    private static LayerData[] RarityLayers(CardTemplate template) =>
    [
        template.CardBase, template.Border, template.Corners, template.Banner, template.ImageBackground,
        template.DescriptionBox, template.EnergyContainer
    ];

    private static Texture2D[][] RarityOptions(RarityVisual visuals) =>
    [
        visuals.BaseOptions, visuals.BorderOptions, visuals.CornerOptions, visuals.BannerOptions,
        visuals.ImageBackgroundOptions, visuals.DescriptionBoxOptions, visuals.EnergyContainerOptions
    ];

    private static LayerData[] BaseLayers(CardTemplate template) =>
        [template.Art, template.Symbol, template.EnergyFill1, template.EnergyFill2];

    private static Texture2D[][] BaseOptions(BaseCardType baseType) =>
        [baseType.ArtOptions, baseType.SymbolOptions, baseType.EnergyFill1Options, baseType.EnergyFill2Options];

    // Gem textures are always assigned so the shader layer arrays stay aligned.
    private void AssignGems(CardShaderRenderer renderer, CardTemplate cardTemplate, GemLook[] gems)
    {
        for (var i = 0; i < cardTemplate.GemSockets.Length; i++)
        {
            var element = (Element)i;
            var gemVis = _gemVisuals.FirstOrDefault(gv => gv.Element == element);
            if (gemVis != null) SetGemVisuals(renderer, cardTemplate, gemVis, i, gems[i]);
        }
    }

    /// <remarks>
    ///     The rarity effect waits for the art's bevel map, which is baked off the main thread the first time
    ///     that art is shown; until then the card shows its condition effect only.
    /// </remarks>
    private static void ShowArtEffects(CardShaderRenderer renderer, ArtEffectPlan effects, float seed, Texture2D? art)
    {
        if (!effects.NeedsBevelMap || art == null)
        {
            renderer.SetArtEffects(effects.Rarity, effects.Condition, seed, null);
            return;
        }

        // The request number lets a map that arrives after a newer generation of this card be ignored.
        var request = renderer.SetArtEffects(RarityEffect.None, effects.Condition, seed, null);
        var rendererId = renderer.GetInstanceId();
        CardEffectNormalMapCache.Request(art, map =>
        {
            // The card may have been freed while its map was baking.
            if (GodotObject.InstanceFromId(rendererId) is CardShaderRenderer waiting)
                waiting.SetArtNormalMap(request, effects.Rarity, map);
        });
    }

    private static void SetGemVisuals(
        CardShaderRenderer renderer,
        CardTemplate cardTemplate,
        GemVisual gemVis,
        int i,
        GemLook gem)
    {
        cardTemplate.GemSockets[i].Texture = gemVis.SocketTexture;
        cardTemplate.Gems[i].Texture = gem.Positive ? gemVis.PositiveGemTexture : gemVis.NegativeGemTexture;

        var tint = gem.Positive ? gemVis.PositiveEmissionColor : gemVis.NegativeEmissionColor;
        var strength = CardLookPlanner.GemStrength(
            gem, gemVis.PositiveEmissionStrength, gemVis.NegativeEmissionStrength);
        renderer.SetGemEmission(i, tint, strength);
    }
}
