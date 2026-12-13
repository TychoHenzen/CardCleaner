using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;
using CardCleaner.Scripts.Features.Shop.Pricing;

namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>
///     The level as a store of records. Whole-level moves (<see cref="Put" />, <see cref="TakeLast" />) go into the
///     next free seat and out of the last one put on. The by-place moves (<see cref="PeekAt" />, <see
///     cref="CanPutAt" />, <see cref="PutAt" />, <see cref="TakeAt" />) act on one named seat, which is how a click on
///     a place of the card display moves that place's card and leaves the others where they are.
/// </summary>
public partial class ShelfLevel
{
    public StoredItem? Peek() =>
        Last is { } last && StoredItemBodies.IsRecorded(last) ? StoredItemBodies.CurrentRecordOf(last) : null;

    public bool CanPut(StoredItem item) => IsVisibleInTree() && CanTake(ShelfPlacementRule.From(item));

    public bool Put(StoredItem item) =>
        CanPut(item) && NextSeatFor(ShelfPlacementRule.From(item)) is { } seat && PutInto(seat, item);

    // The last body leaves as its record (a container without a seed draws one now) and is freed; its price goes
    // with it.
    public StoredItem? TakeLast() => Last is { } last ? TakeBody(last) : null;

    /// <summary>
    ///     The card in <paramref name="seat" /> as a record, or null when the place holds nothing. What a click on
    ///     that place takes.
    /// </summary>
    public static StoredItem? PeekAt(DeckSlot seat) =>
        seat.Cards is [.., var top] && StoredItemBodies.IsRecorded(top) ? StoredItemBodies.CurrentRecordOf(top) : null;

    /// <summary>
    ///     Whether <see cref="PutAt" /> would put <paramref name="item" /> into <paramref name="seat" /> now: the seat
    ///     is this level's, free, and takes the item's stock, which the level takes too.
    /// </summary>
    public bool CanPutAt(DeckSlot seat, StoredItem item)
    {
        var stock = ShelfPlacementRule.From(item);
        return IsVisibleInTree() && IsSeatOfThis(seat) && ShelfPlacementRule.LevelTakes(Kind, Holds, stock)
               && seat.CanTake(stock);
    }

    /// <summary>
    ///     Puts <paramref name="item" /> into <paramref name="seat" />, the place the player aimed at, and not into the
    ///     first free seat. False, with nothing changed, when that place is taken or the level does not take the item.
    /// </summary>
    public bool PutAt(DeckSlot seat, StoredItem item) => CanPutAt(seat, item) && PutInto(seat, item);

    /// <summary>
    ///     Takes the card in <paramref name="seat" /> out as its record and frees it, leaving every other seat as it
    ///     was. Null when the place holds nothing.
    /// </summary>
    public StoredItem? TakeAt(DeckSlot seat) =>
        IsSeatOfThis(seat) && seat.Cards is [.., var top] ? TakeBody(top) : null;

    private bool IsSeatOfThis(DeckSlot seat) => seat.GetParent() == this;

    // Builds the item as a body in the seat, at the level's price, and locks it there.
    private bool PutInto(DeckSlot seat, StoredItem item)
    {
        var price = ShelfPlacementRule.PriceOnPut(Kind, Count == 0, LevelPrice(), StockPrices.Of(item));
        var at = new Transform3D(seat.GlobalBasis, seat.SeatPosition(seat.Cards.Count));
        if (StoredItemBodies.Build(StockPrices.With(item, price), seat, at, Spawning()) is not { } body)
            return false;
        if (seat.TryLock(body))
            return true;

        // Out of the tree at once, before any physics step can report it entering a seat's trigger.
        seat.RemoveChild(body);
        body.QueueFree();
        return false;
    }

    // The body leaves as its record (a container without a seed draws one now) and is freed; its price goes with it.
    private static StoredItem? TakeBody(RigidBody3D body)
    {
        if (!StoredItemBodies.IsRecorded(body) || body.GetParent() is not DeckSlot seat)
            return null;

        var record = StoredItemBodies.RecordOf(body);
        seat.ReleaseCard(body);
        seat.RemoveChild(body);
        body.QueueFree();
        return record;
    }
}
