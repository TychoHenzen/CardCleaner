using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Features.Packs.Components;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>
///     Market value of one stocked body: a card from its signature, a booster or pack from the product prices.
///     Zero for a box, any other body, or nothing. Read on demand, never cached.
/// </summary>
public static class StockMarketValue
{
    public static int ForCard(CardController? card)
    {
        if (card is not { HasSignature: true })
            return 0;

        var signature = card.Signature;
        return CardMarketValue.For(SignatureCardHelper.DetermineRarity([signature]), signature);
    }

    public static int For(RigidBody3D? body)
    {
        return body switch
        {
            CardController card => ForCard(card),
            CardContainer container when ProductMarketPrices.HasMarketPrice(container.Kind) =>
                ProductMarketPrices.For(container.Kind),
            _ => 0
        };
    }
}
