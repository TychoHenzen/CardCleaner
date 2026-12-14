using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The key hints of the player's one hand: what the right button and Q do to the front item (a carried pile goes
///     down with Q or is thrown with the left button), the wheel once more than one item is held, the strap key once
///     two cards are held, Shift-click when it would take many, and Shift with the right button when it would pick up
///     the aimed pile whole.
/// </summary>
public static class HandHints
{
    // The hints shown after the front item's, each while its condition holds, in this order.
    private static readonly (Func<HandHintState, bool> Shows, ControlHint Hint)[] Extras =
    [
        (state => state.Count > 1, new ControlHint("Wheel", "Bring the next item to the front")),
        (state => state.Cards >= CardBundleRules.FewestToStrap, new ControlHint("V", "Strap the cards into a deck")),
        (state => state.ShiftTakesMany, new ControlHint("Shift+LMB", "Take as many as fit")),
        (state => state.ShiftRightTakesPile, new ControlHint("Shift+RMB", "Pick up the whole pile")),
    ];

    public static IReadOnlyList<ControlHint> For(HandHintState state)
    {
        if (state.AimingDrop && state.Cards > 0)
            return [new ControlHint("Release RMB", state.Cards == 1 ? "Set the card down" : "Set the cards down")];

        return FrontHints(state)
            .Concat(Extras.Where(extra => extra.Shows(state)).Select(extra => extra.Hint))
            .ToList();
    }

    private static IEnumerable<ControlHint> FrontHints(HandHintState state) => state switch
    {
        { HoldsPile: true } => [new ControlHint("Q", "Put it down"), new ControlHint("LMB", "Throw the pile")],
        { Count: 0 } => [],
        { Front: { } kind } => ContainerHints(kind, state),
        _ => CardHints(state)
    };

    private static IEnumerable<ControlHint> CardHints(HandHintState state)
    {
        var cards = state.Cards == 1 ? "1 card" : $"{state.Cards} cards";
        yield return new ControlHint("RMB", $"Hold to aim, release to set down ({cards} in hand)");
        yield return new ControlHint("Q", "Put the card down");
        yield return new ControlHint("X", "Drop the front card");
    }

    private static IEnumerable<ControlHint> ContainerHints(CardContainerKind kind, HandHintState state)
    {
        var name = CardContainerKindText.NameOf(kind);
        yield return new ControlHint("RMB", kind switch
        {
            CardContainerKind.Box => $"{(state.LidOpen ? "Close" : "Open")} the {name}",
            CardContainerKind.Pack => $"Empty the {name} into your hand",
            _ when !state.BoosterFits => "No room in your hand for its cards",
            _ => $"Open the {name}",
        });
        yield return new ControlHint("Q", "Put it down");
        if (kind == CardContainerKind.Box && state.LidOpen)
            yield return new ControlHint("LMB",
                state.ItemsInside > 0 ? "Put one on the floor" : "Throw it in a trash can");
    }
}
