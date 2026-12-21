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
    public static ClickPlan? ForNothing(IHand hand) =>
        HandClickRules.OntoNothing(CarriesPile(hand), HeldOpenBox(hand)) is { } click
            ? new ClickPlan(click.Prompt, click.ThrowsPile ? hand.ThrowPile : hand.PutOneDown)
            : null;

    /// <summary>
    ///     The pile Shift and the right button pick up whole: the aimed <paramref name="target" /> when it is a pile
    ///     and the hand is empty (<see cref="HandClickRules.TakesWholePile" />). Null otherwise, and the right button
    ///     then does what it does without Shift.
    /// </summary>
    public static CardBundle? WholePile(IHand hand, IInteractable? target) =>
        target is CardBundle { Kind: CardBundleKind.Pile } pile
        && HandClickRules.TakesWholePile(hand.Count, hand.CanTake(pile))
            ? pile
            : null;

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
        return HandClickRules.ShiftTakes(SourceOf(hand), aimed.Store, aimed.Kind, aimed.Part,
            RoomFor(hand, aimed.Store));
    }

    // The store a target fronts, its kind, and the part of it the aim hit. Piles and decks are all stock.
    private static Aimed? StoreAt(IInteractable target, Vector3 point) => target switch
    {
        ShelfLevelTarget { Level: { } level } shelf when GodotObject.IsInstanceValid(level) =>
            shelf.Place is { } place
                ? new Aimed(place, HandClickRules.KindOf(level.Kind), HandClickRules.PartOfPlace(place.Count))
                : new Aimed(level, HandClickRules.KindOf(level.Kind), level.PartAt(point)),
        CardBundle bundle => new Aimed(bundle, HandClickRules.KindOf(bundle.Kind), AimPart.Stock),
        CardContainer { IsHeld: false, IsLidOpen: true, Storage: { } storage } =>
            new Aimed(storage, StoreKind.OpenBox, storage.PartAt(point)),
        _ => null
    };

    private static Aimed ForShift(IHand hand, Aimed aimed) =>
        aimed.Store is ShelfLevelTarget.PlaceStore place
        && HandClickRules.ShiftTakesLevel(SourceOf(hand), place.Count)
            ? aimed with { Store = place.Level }
            : aimed;

    private static ClickPlan? Store(IHand hand, IInteractable target, Aimed aimed, bool shift)
    {
        var source = SourceOf(hand);
        var click = HandClickRules.Store(source, aimed.Store, aimed.Kind, aimed.Part, shift,
            RoomFor(hand, aimed.Store), () => (aimed.Store as ShelfLevelTarget.PlaceStore)?.CardName);
        if (click.Decision.Move != TransferMove.PickUp)
            return Plan(click.Prompt, () => ItemTransfer.Apply(click.Decision, source, aimed.Store) > 0);

        return target is CardContainer container && hand.CanTake(container)
            ? Plan(click.Prompt, () => hand.TryTake(container))
            : null;
    }

    private static ClickPlan? Trash(IHand hand)
    {
        var heldBox = hand.Front is CardContainer { Kind: CardContainerKind.Box, Storage: { } storage }
            ? storage
            : null;
        return Plan(HandClickRules.TrashPrompt(heldBox), hand.DiscardFront);
    }

    private static int RoomFor(IHand hand, IItemStore store) =>
        HandClickRules.RoomFor(store, hand.RoomFor, hand.Room);

    // What a click takes from: the open cardboard box in front, else the hand itself.
    private static IItemStore SourceOf(IHand hand) => HeldOpenBox(hand) ?? (IItemStore)hand;

    // The store of the open cardboard box in front, which is then the source of a click.
    private static CartonStorage? HeldOpenBox(IHand hand) =>
        hand.Front is CardContainer { IsLidOpen: true, Storage: { } storage } ? storage : null;

    private static ClickPlan? Plan(string? prompt, System.Func<bool> apply) =>
        prompt == null ? null : new ClickPlan(prompt, apply);

    private readonly record struct Aimed(IItemStore Store, StoreKind Kind, AimPart Part);
}
