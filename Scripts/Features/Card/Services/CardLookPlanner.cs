using System;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Decides what a card looks like from its signature and look seed: its rarity, which option each layer shows,
///     the base type, the gems and the effects on the art. It answers in numbers, so the generator only has to put
///     the chosen textures on the layers. The random draws come in the order the layers are listed.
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
        var all = Enumerable.Range(0, catalog.BaseTypeCount).ToArray();
        if (look.HasValue)
            return all.Length == 0 ? -1 : SignatureCardHelper.PickUniform(rng, all);

        var matches = all
            .Select(index => (Index: index, Weight: catalog.BaseTypeMatchWeight(index, signature)))
            .Where(match => match.Weight.HasValue)
            .ToArray();
        if (matches.Length == 0) return -1;

        var weights = matches.Select(match => match.Weight!.Value).ToArray();
        return matches[SignatureCardHelper.SelectWeightedIndex(rng, weights)].Index;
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
        return signature.Elements.Select(raw => new GemLook(raw >= 0, MathF.Abs(raw))).ToArray();
    }
}
