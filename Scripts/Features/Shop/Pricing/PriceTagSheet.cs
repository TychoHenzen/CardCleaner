using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>What a shelf price tag prints and says, and the fixed values of the tag.</summary>
public static class PriceTagSheet
{
    /// <summary>Layer 3, in the InteractionSystem mask.</summary>
    public const uint InteractableLayerBit = 4;

    /// <summary>Metres from which a tag can be used when it sets no range of its own.</summary>
    public const float DefaultInteractionRange = 3.0f;

    /// <summary>What the stock sells for: its set price, else its market price; 0 when nothing is for sale.</summary>
    public static int Asking(int marketValue, int? setPrice) => marketValue <= 0 ? 0 : setPrice ?? marketValue;

    /// <summary>True when there is stock worth a price to set.</summary>
    public static bool CanPrice(int marketValue) => marketValue > 0;

    /// <summary>The aim prompt.</summary>
    public static string Prompt(int asking) => $"Set price (now {asking})";

    /// <summary>The printed price, blank when nothing is for sale.</summary>
    public static string Tag(int marketValue, int asking) => marketValue > 0 ? $"{asking}" : string.Empty;

    /// <summary>
    ///     What the shop calls a card: "Rare card", or "Rare special card" for a card that shows its signature.
    /// </summary>
    public static string CardName(CardSignature signature)
    {
        var rarity = SignatureCardHelper.DetermineRarity([signature]);
        return signature.HasMagicalPotential() ? $"{rarity} special card" : $"{rarity} card";
    }
}
