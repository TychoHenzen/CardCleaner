using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     Which things the hand takes and which fill it, and what its right button does to a container. The order and
///     capacity of the items it holds are <see cref="HandItems{T}" />'s.
/// </summary>
public static class HandRules
{
    /// <summary>A booster box, a cardboard box and a pile each fill the hand.</summary>
    public static bool IsExclusive(HeldItem item) =>
        item.Kind is HeldKind.BoosterBox or HeldKind.CardboardBox or HeldKind.Pile;

    /// <summary>
    ///     Whether the hand takes a thing of this kind at all: a card, a sealed container, or a pile with cards in it.
    ///     A deck is never carried whole. Whether there is room is <see cref="HandItems{T}.CanAdd" />'s rule.
    /// </summary>
    public static bool Takes(HeldItem item) => item.Kind switch
    {
        HeldKind.Card => true,
        HeldKind.Booster or HeldKind.BoosterBox or HeldKind.CardboardBox => !item.Opened,
        HeldKind.Pile => item.PileCards > 0,
        _ => false
    };

    /// <summary>What the right button does to a held container of <paramref name="kind" />.</summary>
    public static ContainerUse UseOf(CardContainerKind kind) => kind switch
    {
        CardContainerKind.Box => ContainerUse.SwingLid,
        CardContainerKind.Pack => ContainerUse.EmptyIntoHand,
        _ => ContainerUse.OpenInHand
    };
}

/// <summary>What the right button does to the container in front.</summary>
public enum ContainerUse
{
    /// <summary>A cardboard box's flaps swing open or shut.</summary>
    SwingLid,

    /// <summary>A booster box leaves the hand, used up, and its booster packs take its place.</summary>
    EmptyIntoHand,

    /// <summary>A booster opens in the hand, and its cards go into the hand.</summary>
    OpenInHand
}
