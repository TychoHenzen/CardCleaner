using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>What a card with a signature is worth on the market.</summary>
public static class CardMarketValue
{
    /// <summary>The market price of a card with this signature, 0 for a card with none.</summary>
    public static int For(CardSignature? signature)
    {
        if (signature is not { } shown)
            return 0;

        var rarity = SignatureCardHelper.DetermineRarity([shown]);
        var intensity = CardEffectMapping.IntensityOf(shown.Elements);
        return CardValue.For(rarity, intensity, shown.HasMagicalPotential());
    }
}
