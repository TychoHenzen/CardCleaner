namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>What the Add button of a Stock card reads and whether it works.</summary>
/// <param name="Text">The button text.</param>
/// <param name="Disabled">Whether pressing is refused.</param>
/// <param name="Unsellable">Whether the item has no scene or no positive price, so it is never for sale.</param>
public readonly record struct CardButton(string Text, bool Disabled, bool Unsellable);

/// <summary>The decisions about a Stock card. No engine types.</summary>
public static class StockCardRules
{
    /// <summary>Whether an item with this scene and price can be sold at all.</summary>
    public static bool IsSellable(bool hasScene, int price) => hasScene && price > 0;

    /// <summary>The Add button of an item at the shop level <paramref name="level" />.</summary>
    public static CardButton Button(bool hasScene, int price, StockEntry entry, int level)
    {
        if (!IsSellable(hasScene, price))
            return new CardButton(OrderingSheet.LockLabel(null), true, true);

        return entry.IsLocked(level)
            ? new CardButton(OrderingSheet.LockLabel(entry.RequiredLevel), true, false)
            : new CardButton("Add", false, false);
    }
}
