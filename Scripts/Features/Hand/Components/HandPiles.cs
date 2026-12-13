using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>Where a body goes when the player lets go of the front item: set down with Q, or a pile thrown.</summary>
internal static class HandPiles
{
    /// <summary>
    ///     Where Q sets <paramref name="front" /> down, ahead of <paramref name="anchor" />, short of anything solid. A
    ///     pile of <paramref name="pileCount" /> cards goes down level and further out when its rim would come near the
    ///     eye's line down.
    /// </summary>
    public static Vector3 PutDownPoint(Node3D anchor, RigidBody3D front, int? pileCount, float putDownDistance)
    {
        if (pileCount is not { } count)
            return SightStop.Ahead(anchor, front, putDownDistance);

        // ASSUMPTION: a pile goes down level, turned to the player's heading, as a strapped deck does (Risk Low);
        // carried, it tilts with the view, and a tilted pile would land on its rim.
        front.GlobalBasis = new Basis(Vector3.Up, anchor.GlobalRotation.Y);
        return SightStop.LetGo(anchor, front, anchor.GlobalPosition,
            HandLayout.PileSetDownPoint(anchor.GlobalTransform, count, putDownDistance));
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
