namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>Which stocked shelf levels become offers, and at what price.</summary>
internal static class ShelfOfferRules
{
    /// <summary>
    ///     The offer for a level, or null when the level has no price tag, holds nothing or holds stock with no
    ///     market value.
    /// </summary>
    public static ShelfOffer? For(string offerId, int stocked, int? askingValue, int? marketValue)
    {
        if (askingValue is not { } asking || marketValue is not > 0 || stocked == 0)
            return null;

        return new ShelfOffer(offerId, asking, marketValue.Value);
    }
}
