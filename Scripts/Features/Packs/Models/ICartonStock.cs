using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     What a cardboard box holds and the decisions about getting items in and out of it, with no node: the box's
///     node keeps the tree, the physics and the view, and answers the callbacks this model takes. A box comes packed
///     with eight booster boxes it has not drawn seeds for, and becomes a list of real items the first time anything
///     goes in or out.
/// </summary>
public interface ICartonStock
{
    /// <summary>Raised with what the box shows whenever its contents change or are restored.</summary>
    event Action<BoxContents>? Changed;

    /// <summary>True until anything goes in or out: the box still holds the eight booster boxes it came with.</summary>
    bool IsFresh { get; }

    /// <summary>How many items the box holds.</summary>
    int Count { get; }

    /// <summary>What the box holds in the order the items went in; a fresh box lists its booster boxes.</summary>
    IReadOnlyList<StoredItem> Items { get; }

    /// <summary>What a save stores: the items once any went in or out, or null for a fresh box.</summary>
    IReadOnlyList<StoredItem>? SavedItems { get; }

    /// <summary>What the box shows, packed; looking at a fresh box draws no seed.</summary>
    BoxContents Shown { get; }

    /// <summary>
    ///     Sets what the box holds as a save stored it: <paramref name="items" /> in order, or a fresh box when null.
    ///     An item that no longer fits is left out and logged.
    /// </summary>
    void Restore(IReadOnlyList<StoredItem>? items);

    /// <summary>The last item <paramref name="accepts" /> allows; looking draws no seed.</summary>
    StoredItem? PeekLast(Func<StoredItem, bool> accepts);

    /// <summary>
    ///     True when the flaps are open (<paramref name="lidOpen" />) and the packer finds room for
    ///     <paramref name="item" />: a card, booster pack or booster box, never another cardboard box.
    /// </summary>
    bool CanPut(StoredItem item, bool lidOpen);

    /// <summary>Puts <paramref name="item" /> in where the packer finds room; false, unchanged, if none.</summary>
    bool Put(StoredItem item, bool lidOpen);

    /// <summary>
    ///     Puts a body that lies on the box in: false when it was already turned away for lack of room, when nothing
    ///     fits, or when the packer finds no room. <paramref name="record" /> is asked only once there is room, after
    ///     the box's own seed is settled, so a draw order is kept.
    /// </summary>
    bool TryAdmit(ulong bodyId, ItemShape shape, Func<StoredItem> record);

    /// <summary>
    ///     Takes out the last item <paramref name="accepts" /> allows once <paramref name="give" /> has taken it; the
    ///     items after it are packed again, and those that no longer fit come back as spilled. Null, with no seed drawn,
    ///     when nothing is accepted. <paramref name="give" /> is asked about the item as the box would hand it over, with
    ///     its seed, so a fresh box settles its seed first: when <paramref name="give" /> refuses, the result is null
    ///     and nothing leaves the box, but the box is no longer fresh and its seed stays drawn.
    /// </summary>
    CartonTake? TakeLast(Func<StoredItem, bool> accepts, Func<StoredItem, bool> give);

    /// <summary>How many items the box holds that <paramref name="accepts" /> takes.</summary>
    int CountOf(Func<StoredItem, bool> accepts);

    /// <summary>
    ///     The index of the first store that takes any item, trying the last item first, or -1 when none does.
    /// </summary>
    int NextStore<TStore>(IReadOnlyList<TStore> stores, Func<TStore, StoredItem, bool> canPut);
}
