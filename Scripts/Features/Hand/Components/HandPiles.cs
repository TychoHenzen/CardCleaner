using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>Where a body goes when the player lets go of the front item: set down with Q, or a pile thrown.</summary>
internal static class HandPiles
{
    /// <summary>What the hand's rules (<see cref="HandRules" />) need to know about <paramref name="body" />.</summary>
    public static HeldItem Describe(Node3D body) => body switch
    {
        CardController => new HeldItem(HeldKind.Card),
        CardContainer container => new HeldItem(KindOf(container.Kind), Opened: container.IsOpened),
        _ when PileCount(body) is { } cards => new HeldItem(HeldKind.Pile, cards),
        _ => new HeldItem(HeldKind.Other)
    };

    private static HeldKind KindOf(CardContainerKind kind) => kind switch
    {
        CardContainerKind.Box => HeldKind.CardboardBox,
        CardContainerKind.Pack => HeldKind.BoosterBox,
        _ => HeldKind.Booster
    };

    /// <summary>
    ///     How many cards <paramref name="body" /> holds when it is a pile, the one kind of card bundle the hand
    ///     carries; null otherwise.
    /// </summary>
    public static int? PileCount(Node3D body) =>
        body is CardBundle { Kind: CardBundleKind.Pile } pile ? pile.Count : null;

    /// <summary>
    ///     Where Q sets <paramref name="front" /> down, ahead of <paramref name="anchor" />, short of anything solid
    ///     and never in the player's body (<see cref="SightStop.SetDownAhead" />). What fills the hand
    ///     (<see cref="HandRules.IsExclusive" />, a pile or a box) goes down level, turned to the player's heading. A
    ///     pile goes further out when its rim would come near the eye's line down.
    /// </summary>
    public static Vector3 PutDownPoint(Node3D anchor, RigidBody3D front, float putDownDistance)
    {
        // ASSUMPTION: what the hand carries level (a pile or a box) goes down level, turned to the player's heading, as
        // a strapped deck does (Risk Low); carried, it tilts with the view, and a tilted pile would land on its rim and
        // a tilted box on its side, with a footprint nobody can tell before it falls.
        var level = HandRules.IsExclusive(Describe(front));
        if (level)
            front.GlobalBasis = new Basis(Vector3.Up, anchor.GlobalRotation.Y);

        return PileCount(front) is { } count
            ? SightStop.LetGo(anchor, front, anchor.GlobalPosition,
                HandPoses.PileSetDownPoint(anchor.GlobalTransform, count, putDownDistance))
            : SightStop.SetDownAhead(anchor, front, putDownDistance, level);
    }

    /// <summary>Where a thrown pile leaves the hand from, and the velocity it leaves with.</summary>
    public readonly record struct Release(Vector3 At, Vector3 Velocity);

    /// <summary>
    ///     Turns <paramref name="pile" /> level and returns its <see cref="Release" />: where it leaves the hand from
    ///     and how fast it goes. It leaves from where it hangs, short of anything solid on the line from the eye, and
    ///     passes through the player, whom it starts beside, until it is clear of them.
    /// </summary>
    public static Release Throw(Node3D anchor, CardBundle pile)
    {
        pile.GlobalBasis = new Basis(Vector3.Up, anchor.GlobalRotation.Y);
        var at = SightStop.LetGo(anchor, pile, anchor.GlobalPosition, pile.GlobalPosition);
        PlayerPassThrough.Start(pile, anchor);
        return new Release(at, PileThrow.Velocity(-anchor.GlobalBasis.Z, pile.Count));
    }
}
