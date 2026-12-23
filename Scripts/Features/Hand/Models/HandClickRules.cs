using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The decisions of a left click, over the stores it may move items between: which kind a store is, how a Shift
///     click and an open box change it, and the prompt that names exactly what the click does. The hand's router
///     (<c>HandClickPlans</c>) reads the target under the crosshair and turns these into click plans.
/// </summary>
public static class HandClickRules
{
    /// <summary>The prompt of a click on nothing while a pile is carried.</summary>
    public const string ThrowPilePrompt = "Throw the pile";

    /// <summary>The furniture a level belongs to names the store, so a prompt uses the name it was bought by.</summary>
    public static StoreKind KindOf(ShelfKind kind) => kind switch
    {
        ShelfKind.CardShelf => StoreKind.CardTable,
        ShelfKind.StorageRack => StoreKind.StorageRack,
        _ => StoreKind.ShelfLevel
    };

    /// <summary>The store a deck or a pile is.</summary>
    public static StoreKind KindOf(CardBundleKind kind) =>
        kind == CardBundleKind.Deck ? StoreKind.Deck : StoreKind.Pile;

    /// <summary>What an aim at one place of the card display hits: its card, or the free place.</summary>
    public static AimPart PartOfPlace(int count) => count > 0 ? AimPart.Stock : AimPart.Space;

    /// <summary>
    ///     Whether a Shift click on one place of the card display, holding <paramref name="placeCount" /> items, is a
    ///     click on its whole level instead. A plain click on a place moves that place's card only. Shift keeps the
    ///     level's rule (as many cards as the hand has room for, the last first) from a stocked place; on an empty
    ///     place it takes nothing. An open box in front (<paramref name="source" />) puts whatever the key, and Shift
    ///     changes nothing for it, so an occupied place stays a place that takes nothing (a Shift plan that put into
    ///     the level's first free place would make the prompt promise a put the plain click never makes).
    /// </summary>
    public static bool ShiftTakesLevel(IItemStore source, int placeCount) =>
        source is not IPickingStore && placeCount > 0;

    /// <summary>
    ///     How many of the store's next items the hand takes: a booster box fills the hand, so a Shift take of booster
    ///     boxes takes one. An empty store leaves the hand's free room.
    /// </summary>
    public static int RoomFor(IItemStore store, Func<StoredItem, int> roomFor, int freeRoom) =>
        store.Peek() is { } next ? roomFor(next) : freeRoom;

    /// <summary>
    ///     The click on <paramref name="store" />. <paramref name="placeName" /> names the card of one place of the
    ///     card display ("Rare card") when the click takes it, so the prompt says which card is aimed at.
    /// </summary>
    public static StoreClick Store(
        IItemStore source,
        IItemStore store,
        StoreKind kind,
        AimPart part,
        bool shift,
        int handRoom,
        Func<string?> placeName)
    {
        var decision = ItemTransfer.Decide(source, handRoom, store, kind, part, shift);
        if (decision.Move == TransferMove.PickUp)
            return new StoreClick(decision, TransferPrompt.For(decision, null, kind, store.Count));

        var item = decision.Move == TransferMove.Put ? ItemTransfer.NextToPut(source, store) : store.Peek();
        var name = decision.Move == TransferMove.TakeOne ? placeName() : null;
        return new StoreClick(decision, TransferPrompt.For(decision, item, kind, store.Count, name));
    }

    /// <summary>
    ///     How many items a Shift-click on <paramref name="store" /> would take now (0 when it takes none).
    /// </summary>
    public static int ShiftTakes(IItemStore source, IItemStore store, StoreKind kind, AimPart part, int handRoom)
    {
        var decision = ItemTransfer.Decide(source, handRoom, store, kind, part, true);
        return decision.Move == TransferMove.TakeMany ? decision.Count : 0;
    }

    /// <summary>
    ///     The click on nothing: a carried pile is thrown, else the open box in front sets its last item down where the
    ///     player aims. Null without a pile or a box, or while the box is empty.
    /// </summary>
    public static NothingClick? OntoNothing(bool carriesPile, IItemStore? heldBox)
    {
        if (carriesPile)
            return new NothingClick(true, ThrowPilePrompt);
        if (heldBox == null)
            return null;

        var decision = ItemTransfer.DecideFromHeldBoxOntoNothing(heldBox);
        return TransferPrompt.For(decision, heldBox.Peek(), StoreKind.OpenBox, heldBox.Count) is { } prompt
            ? new NothingClick(false, prompt)
            : null;
    }

    /// <summary>The prompt of a click on the trash can, which takes only an empty held box; null otherwise.</summary>
    public static string? TrashPrompt(IItemStore? heldBox) =>
        TransferPrompt.For(ItemTransfer.DecideTrash(heldBox), null, StoreKind.OpenBox, 0);

    /// <summary>
    ///     Whether Shift and the right button pick up the aimed pile whole: the hand is empty, so the pile becomes its
    ///     only item, and it would take it.
    /// </summary>
    public static bool TakesWholePile(int handCount, bool canTake) => handCount == 0 && canTake;

    /// <summary>
    ///     What a click on nothing does: it throws the carried pile, or else sets an item down out of the held box.
    /// </summary>
    public readonly record struct NothingClick(bool ThrowsPile, string Prompt);
}
