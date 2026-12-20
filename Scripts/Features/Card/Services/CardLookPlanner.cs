using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Decides what a card looks like from its signature and look seed: its rarity, which option each layer shows,
///     the base type, the gems and the effects on the art. It answers in numbers, so the generator only has to put the chosen textures on
///     the layers. The random draws come in the order the layers are listed.
/// </summary>
public static class CardLookPlanner
{
    public static CardLookPlan Plan(CardSignature signature, int? lookSeed, ICardLookCatalog catalog)
    {
        var magical = signature.HasMagicalPotential();
        // A card with magical potential has no look seed; its look comes from its signature.
        var look = magical ? null : lookSeed;
        // The look seed drives the seed and the art choice of a mundane card; rarity and gems stay with the signature.
        var rng = catalog.RandomFor(look.HasValue
            ? unchecked((uint)look.Value)
            : (uint)catalog.SignatureSeed(signature));
        var rarity = SignatureCardHelper.DetermineRarity([signature]);

        var rarityPicks = PickAll(rng, catalog.RarityOptionCounts(rarity));
        var baseType = SelectBaseType(rng, signature, look, catalog);
        var basePicks = baseType < 0 ? null : PickAll(rng, catalog.BaseOptionCounts(baseType));

        return new CardLookPlan(
            rarity,
            magical,
            rarityPicks,
            baseType,
            basePicks,
            GemsOf(signature),
            ArtEffectsOf(signature, rarity),
            look);
    }

    /// <summary>The strength a gem glows with: how far its element is from zero, times the glow of its sign.</summary>
    public static float GemStrength(GemLook gem, float positiveStrength, float negativeStrength)
    {
        return gem.Intensity * (gem.Positive ? positiveStrength : negativeStrength);
    }

    private static int?[]? PickAll(IRandom rng, int[]? optionCounts)
    {
        return optionCounts?.Select(count => SignatureCardHelper.PickOption(rng, count)).ToArray();
    }

    // The base type: by the look seed alone for a mundane card, otherwise by matching the signature. -1 is none.
    private static int SelectBaseType(IRandom rng, CardSignature signature, int? look, ICardLookCatalog catalog)
    {
        if (look.HasValue)
        {
            return catalog.BaseTypeCount == 0
                ? -1
                : SignatureCardHelper.PickUniform(rng, Enumerable.Range(0, catalog.BaseTypeCount).ToArray());
        }

        var candidates = Enumerable.Range(0, catalog.BaseTypeCount)
            .Select(index => (Index: index, Weight: catalog.BaseTypeMatchWeight(index, signature)))
            .Where(candidate => candidate.Weight.HasValue)
            .ToArray();
        return candidates.Length == 0
            ? -1
            : candidates[SignatureCardHelper.SelectWeightedIndex(rng, candidates.Select(c => c.Weight!.Value).ToArray())]
                .Index;
    }

    // Intensity is the mean element magnitude (CardEffectMapping.IntensityOf), so the all-zero signature of an
    // ordinary pack card is Dormant and nearly every common card shows the worn scratches. That is the decided mapping.
    private static ArtEffectPlan ArtEffectsOf(CardSignature signature, CardRarity rarity)
    {
        return new ArtEffectPlan(
            CardEffectMapping.RarityEffectFor(rarity),
            CardEffectMapping.ConditionEffectFor(CardEffectMapping.IntensityOf(signature.Elements)));
    }

    // Every element gets a gem, so the shader layer arrays stay aligned; only cards with magical potential then show
    // the signature along their edges.
    private static GemLook[] GemsOf(CardSignature signature)
    {
        return signature.Elements.Select(raw => new GemLook(raw >= 0, System.MathF.Abs(raw))).ToArray();
    }

}

/// <summary>What the look planner needs to know about the visuals a game has, as counts and weights.</summary>
public interface ICardLookCatalog
{
    int BaseTypeCount { get; }

    /// <summary>The seed a card with no look seed draws its picks from: a hash of its signature.</summary>
    ulong SignatureSeed(CardSignature signature);

    /// <summary>The random source the planner draws a card's picks from, seeded with <paramref name="seed" />.</summary>
    IRandom RandomFor(ulong seed);

    /// <summary>
    ///     The option count of each rarity layer, in <see cref="CardLookPlan.RarityPicks" /> order, or null when the
    ///     rarity has no visual.
    /// </summary>
    int[]? RarityOptionCounts(CardRarity rarity);

    /// <summary>The option count of each layer of base type <paramref name="index" />, in plan order.</summary>
    int[] BaseOptionCounts(int index);

    /// <summary>The chance weight of base type <paramref name="index" /> for the signature, or null if no match.</summary>
    float? BaseTypeMatchWeight(int index, CardSignature signature);
}

/// <summary>
///     The look of one card. <see cref="Look" /> is the look seed it was drawn with: none for a card with magical
///     potential, whose look comes from its signature. A picks array holds one chosen option index per layer, or null for a layer with no
///     option, in the order the catalog counts them: base, border, corners, banner, image background, description box
///     and energy container for the rarity, art, symbol and the two energy fills for the base type.
/// </summary>
public sealed record CardLookPlan(
    CardRarity Rarity,
    bool Magical,
    int?[]? RarityPicks,
    int BaseType,
    int?[]? BasePicks,
    GemLook[] Gems,
    ArtEffectPlan ArtEffects,
    int? Look)
{
    /// <summary>The line printed on the banner.</summary>
    public string RarityName => Rarity.ToString();
}

/// <summary>One element's gem: which sign it shows and how strong the element is, from 0 to 1.</summary>
public readonly record struct GemLook(bool Positive, float Intensity);

/// <summary>The effects of a card's art. The rarity effects read the art's bevel map, which has to be baked first.</summary>
public sealed record ArtEffectPlan(RarityEffect Rarity, ConditionEffect Condition)
{
    public bool NeedsBevelMap => Rarity != RarityEffect.None;
}
