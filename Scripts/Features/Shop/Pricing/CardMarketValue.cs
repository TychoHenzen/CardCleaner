using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>What a card with a signature is worth on the market.</summary>
public static class CardMarketValue
{
    /// <summary>The market price of a card of this rarity, with this signature.</summary>
    public static int For(CardRarity rarity, CardSignature signature) =>
        CardValue.For(rarity, CardEffectMapping.IntensityOf(signature.Elements), signature.HasMagicalPotential());
}
