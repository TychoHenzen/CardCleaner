using System;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The decisions of a <see cref="DeckSlot" /> that need no node: which stock a seat takes, how many bodies it
///     stacks, what an entering body leads to, and where each seat of the stack lies. The slot passes its own values in
///     and applies what comes back.
/// </summary>
public static class DeckSlotRules
{
    // ASSUMPTION (Low): a locked body is saved on its seat to float precision, and the seats of different slots lie
    // far more than this apart, so 5 cm tells a body on a seat from one lying beside the shelf.
    public const float SeatTolerance = 0.05f;

    /// <summary>
    ///     How many bodies of <paramref name="stock" /> a slot stacks: the shelf's stack limit for that stock
    ///     (<see cref="ShelfPlacementRule.StackLimit" />) within the slot's <paramref name="capacity" />.
    /// </summary>
    public static int SeatsFor(ShelfKind kind, int capacity, StockKind stock) =>
        Math.Min(capacity, ShelfPlacementRule.StackLimit(kind, stock) ?? capacity);

    /// <summary>
    ///     Whether a slot that holds <paramref name="count" /> bodies of <paramref name="held" /> (null while empty)
    ///     has room for one more of <paramref name="stock" />: it holds one kind of stock at a time, up to that
    ///     stock's seats.
    /// </summary>
    public static bool HasRoomFor(ShelfKind kind, int capacity, int count, StockKind? held, StockKind stock) =>
        (count == 0 || held == stock) && count < SeatsFor(kind, capacity, stock);

    /// <summary>
    ///     Whether a slot can take one more body at all: it is empty with seats, or its own stock has room.
    /// </summary>
    public static bool HasRoom(ShelfKind kind, int capacity, int count, StockKind? held) =>
        count == 0 ? capacity > 0 : held is { } stock && HasRoomFor(kind, capacity, count, held, stock);

    /// <summary>Whether the shelf takes <paramref name="stock" /> and the stack has room for one more of it.</summary>
    public static bool CanTake(ShelfKind kind, int capacity, int count, StockKind? held, StockKind stock) =>
        ShelfPlacementRule.Accepts(kind, stock) && HasRoomFor(kind, capacity, count, held, stock);

    /// <summary>
    ///     Whether a body is free stock a slot may take: in play (anything carrying a body clears its collision layer)
    ///     and in no slot. A card just taken off a seat is reported to that seat's trigger at once, so this rule is
    ///     what keeps the slot from taking it back.
    /// </summary>
    public static bool IsFree(int collisionLayer, bool heldBySlot) => collisionLayer != 0 && !heldBySlot;

    /// <summary>
    ///     What a body that entered the trigger leads to. <paramref name="stock" /> is what the body is as stock (null
    ///     for anything a slot never holds); <paramref name="free" /> is <see cref="IsFree" /> for it.
    /// </summary>
    public static SlotEntry Entry(bool locksOnEntry, bool processingEntry, StockKind? stock, bool free,
        bool alreadyHere, ShelfKind kind, int capacity, int count, StockKind? held)
    {
        if (processingEntry || !locksOnEntry) return SlotEntry.Ignore;
        if (stock is not { } kindOfStock || !ShelfPlacementRule.Accepts(kind, kindOfStock) || alreadyHere || !free)
            return SlotEntry.Ignore;

        return HasRoomFor(kind, capacity, count, held, kindOfStock) ? SlotEntry.Lock : SlotEntry.Eject;
    }

    /// <summary>
    ///     The world position of the body at <paramref name="index" /> in a slot's stack: <paramref name="position" />
    ///     plus <paramref name="index" /> times <paramref name="stack" />, both turned with the slot.
    /// </summary>
    public static Vector3 SeatPosition(Transform3D slot, Vector3 position, Vector3 stack, int index) =>
        slot * (position + stack * index);

    /// <summary>
    ///     The index of the seat <paramref name="point" /> lies on: the nearest of the slot's seats within
    ///     <see cref="SeatTolerance" /> of it, or null when it lies on none.
    /// </summary>
    public static int? SeatAt(Transform3D slot, Vector3 position, Vector3 stack, int capacity, Vector3 point)
    {
        int? nearest = null;
        var nearestDistance = SeatTolerance;
        for (var index = 0; index < capacity; index++)
        {
            var distance = SeatPosition(slot, position, stack, index).DistanceTo(point);
            if (distance > nearestDistance)
                continue;

            nearest = index;
            nearestDistance = distance;
        }

        return nearest;
    }
}
