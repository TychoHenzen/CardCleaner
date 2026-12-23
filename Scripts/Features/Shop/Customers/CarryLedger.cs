using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     What a customer carries, in the order it was taken: each item the caller keeps (a body and its level) beside
///     the offer it was taken as. It holds the items as opaque values and never looks inside them.
/// </summary>
internal sealed class CarryLedger<TItem>
{
    private readonly List<(TItem Item, ShelfOffer Offer)> _entries = new();

    public int Count => _entries.Count;

    public void Add(TItem item, ShelfOffer offer) => _entries.Add((item, offer));

    /// <summary>The offers of everything carried, in the order it was taken.</summary>
    public IReadOnlyList<ShelfOffer> Offers() => _entries.Select(entry => entry.Offer).ToList();

    /// <summary>The items of everything carried, in the order it was taken.</summary>
    public IReadOnlyList<TItem> Items() => _entries.Select(entry => entry.Item).ToList();

    public void Clear() => _entries.Clear();
}
