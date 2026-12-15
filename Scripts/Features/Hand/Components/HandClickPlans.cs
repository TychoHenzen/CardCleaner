using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     What a left click on an item does, for every target the hand router claims. A store (a shelf board, a pile or
///     deck, an open cardboard box standing in the world) goes through the one transfer rule (<see cref="ItemTransfer"
///     />) with the part of it the aim hit; a loose card or container is picked up under the hand's own rules; the
///     trash can takes an empty cardboard box. The plan carries the prompt and the move together, so the prompt names
///     exactly what the click does, and a click that would move nothing has no plan.
/// </summary>
internal static class HandClickPlans
{
    /// <summary>Whether the router decides clicks on <paramref name="target" />.</summary>
    public static bool Claims(IInteractable target) =>
        target is ShelfLevelTarget or CardBundle or TrashCan or CardContainer or CardController;

    /// <summary>
    ///     The click on <paramref name="target" /> aimed at <paramref name="point" />, or null when it moves nothing.
    /// </summary>
    public static ClickPlan? For(IHand hand, IInteractable target, Vector3 point, bool shift)
    {
        if (target is TrashCan)
            return Trash(hand);
        if (StoreAt(target, point) is { } aimed)
            return Store(hand, target, shift ? ForShift(hand, aimed) : aimed, shift);

        return target switch
        {
            CardContainer { CanInteract: true } container when hand.CanTake(container) =>
                new ClickPlan(container.Prompt, () => hand.TryTake(container)),
            CardController { CanInteract: true } card when hand.CanTake(card) =>
                new ClickPlan(card.Prompt, () => hand.TryTake(card)),
            _ => null
        };
    }

    /// <summary>
    ///     A click on nothing usable: with a pile carried it throws the pile, and with an open cardboard box in front
    ///     it sets the box's last item down where the player aims.
    /// </summary>
    public static ClickPlan? ForNothing(IHand hand)
    {
        if (CarriesPile(hand))
            return new ClickPlan("Throw the pile", hand.ThrowPile);
        if (HeldOpenBox(hand) is not { } box)
            return null;

        var decision = ItemTransfer.DecideFromHeldBoxOntoNothing(box);
        return Plan(TransferPrompt.For(decision, box.Peek(), StoreKind.OpenBox, box.Count), hand.PutOneDown);
    }

    /// <summary>
    ///     The pile Shift and the right button pick up whole: the aimed <paramref name="target" /> when it is a pile
    ///     and the hand is empty, so the pile becomes its only item. Null otherwise, and the right button then does
    ///     what it does without Shift.
    /// </summary>
    public static CardBundle? WholePile(IHand hand, IInteractable? target) =>
        target is CardBundle { Kind: CardBundleKind.Pile } pile && hand.Count == 0 && hand.CanTake(pile) ? pile : null;

    /// <summary>Whether the hand carries a pile, its only item.</summary>
    public static bool CarriesPile(IHand hand) => hand.Front is CardBundle;

    /// <summary>
    ///     How many items a Shift-click on <paramref name="target" /> would take now (0 when it takes none).
    /// </summary>
    public static int ShiftTakes(IHand hand, IInteractable? target, Vector3 point)
    {
        if (target == null || StoreAt(target, point) is not { } place)
            return 0;

        var aimed = ForShift(hand, place);
        var decision = ItemTransfer.Decide(SourceOf(hand), RoomFor(hand, aimed.Store), aimed.Store, aimed.Kind,
            aimed.Part, true);
        return decision.Move == TransferMove.TakeMany ? decision.Count : 0;
    }

    // The store a target fronts, its kind, and the part of it the aim hit. Piles and decks are all stock.
    private static Aimed? StoreAt(IInteractable target, Vector3 point) => target switch
    {
        ShelfLevelTarget { Level: { } level } shelf when GodotObject.IsInstanceValid(level) =>
            shelf.Place is { } place
                ? new Aimed(place, KindOf(level), place.Count > 0 ? AimPart.Stock : AimPart.Space)
                : new Aimed(level, KindOf(level), level.PartAt(point)),
        CardBundle bundle => new Aimed(bundle, bundle.Kind == CardBundleKind.Deck ? StoreKind.Deck : StoreKind.Pile,
            AimPart.Stock),
        CardContainer { IsHeld: false, IsLidOpen: true, Storage: { } storage } =>
            new Aimed(storage, StoreKind.OpenBox, storage.PartAt(point)),
        _ => null
    };

    // The furniture a level belongs to names the store, so a prompt calls it what the player bought.
    private static StoreKind KindOf(ShelfLevel level) => level.Kind switch
    {
        ShelfKind.CardShelf => StoreKind.CardTable,
        ShelfKind.StorageRack => StoreKind.StorageRack,
        _ => StoreKind.ShelfLevel
    };

    // A plain click on a place of the card display moves that place's card only. Shift keeps the level's rule (as many
    // cards as the hand has room for, the last first) from a stocked place; on an empty place it takes nothing. An open
    // box in front puts whatever the key, and Shift changes nothing for it, so an occupied place stays a place that
    // takes nothing (a Shift plan that put into the level's first free place would make the prompt promise a put the
    // plain click never makes).
    private static Aimed ForShift(IHand hand, Aimed aimed) =>
        SourceOf(hand) is not IPickingStore && aimed.Store is ShelfLevelTarget.PlaceStore { Count: > 0 } place
            ? aimed with { Store = place.Level }
            : aimed;

    private static ClickPlan? Store(IHand hand, IInteractable target, Aimed aimed, bool shift)
    {
        var source = SourceOf(hand);
        var decision = ItemTransfer.Decide(source, RoomFor(hand, aimed.Store), aimed.Store, aimed.Kind, aimed.Part,
            shift);
        if (decision.Move == TransferMove.PickUp)
        {
            return target is CardContainer container && hand.CanTake(container)
                ? Plan(TransferPrompt.For(decision, null, aimed.Kind, aimed.Store.Count),
                    () => hand.TryTake(container))
                : null;
        }

        var item = decision.Move == TransferMove.Put ? ItemTransfer.NextToPut(source, aimed.Store) : aimed.Store.Peek();
        return Plan(PromptOf(decision, item, aimed), () => ItemTransfer.Apply(decision, source, aimed.Store) > 0);
    }

    // A card taken from one place is named by what it is ("Rare card"), so the prompt says which card is aimed at.
    private static string? PromptOf(TransferDecision decision, StoredItem? item, Aimed aimed)
    {
        var name = decision.Move == TransferMove.TakeOne && aimed.Store is ShelfLevelTarget.PlaceStore place
            ? place.CardName
            : null;
        return TransferPrompt.For(decision, item, aimed.Kind, aimed.Store.Count, name);
    }

    private static ClickPlan? Trash(IHand hand)
    {
        var heldBox = hand.Front is CardContainer { Kind: CardContainerKind.Box, Storage: { } storage }
            ? storage
            : null;
        var decision = ItemTransfer.DecideTrash(heldBox);
        return Plan(TransferPrompt.For(decision, null, StoreKind.OpenBox, 0), hand.DiscardFront);
    }

    // How many of the store's next items the hand takes: a booster box fills the hand, so a Shift take of booster
    // boxes takes one.
    private static int RoomFor(IHand hand, IItemStore store) =>
        store.Peek() is { } next ? hand.RoomFor(next) : hand.Room;

    // What a click takes from: the open cardboard box in front, else the hand itself.
    private static IItemStore SourceOf(IHand hand) => HeldOpenBox(hand) ?? (IItemStore)hand;

    // The store of the open cardboard box in front, which is then the source of a click.
    private static CartonStorage? HeldOpenBox(IHand hand) =>
        hand.Front is CardContainer { IsLidOpen: true, Storage: { } storage } ? storage : null;

    private static ClickPlan? Plan(string? prompt, System.Func<bool> apply) =>
        prompt == null ? null : new ClickPlan(prompt, apply);

    private readonly record struct Aimed(IItemStore Store, StoreKind Kind, AimPart Part);
}
