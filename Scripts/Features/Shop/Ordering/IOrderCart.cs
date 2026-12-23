using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     The Stock app cart as the app and its panels see it: one line per item id, merged on add and capped per line.
///     <see cref="OrderCarts.Create" /> builds it, so a node never names the class.
/// </summary>
public interface IOrderCart
{
    /// <summary>The lines in the order they were first added.</summary>
    IReadOnlyList<CartLine> Lines { get; }

    int Total { get; }

    bool IsEmpty { get; }

    int Quantity(string id);

    /// <summary>
    ///     Adds one of the item. False, with the cart unchanged, when it is locked, unpriced or at the cap.
    /// </summary>
    bool TryAdd(StockEntry entry, int shopLevel);

    /// <summary>Takes one of the item out; the line is dropped at zero. An unknown id is ignored.</summary>
    void RemoveOne(string id);

    /// <summary>Drops the whole line for the item. An unknown id is ignored.</summary>
    void RemoveLine(string id);

    void SetQuantity(string id, int quantity);

    void Clear();
}
