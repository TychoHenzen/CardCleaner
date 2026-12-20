using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>The shop price a stored item carries.</summary>
public static class StoredItemPrices
{
    /// <summary>The price the item was given, or null for an item with none.</summary>
    public static int? Of(StoredItem item) => item switch
    {
        StoredCard card => card.Price,
        StoredContainer container => container.Price,
        _ => null
    };

    /// <summary>The item with its price replaced.</summary>
    public static StoredItem With(StoredItem item, int? price) => item switch
    {
        StoredCard card => card with { Price = price },
        StoredContainer container => container with { Price = price },
        _ => item
    };
}
