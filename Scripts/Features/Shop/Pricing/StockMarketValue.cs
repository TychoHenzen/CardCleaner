using CardCleaner.Scripts.Features.Card.Controllers;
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
        return CardMarketValue.For(card is { HasSignature: true } ? card.Signature : null);
    }

    public static int For(RigidBody3D? body)
    {
        return body switch
        {
            CardController card => ForCard(card),
            CardContainer container => ProductMarketPrices.ForOrZero(container.Kind),
            _ => 0
        };
    }
}
