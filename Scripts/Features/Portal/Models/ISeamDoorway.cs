using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     The state of a wall seam: when it shows and opens, how its door moves and when a player steps through it. The
///     seam node reads the tree and the physics space, asks this, and carries the answer out.
/// </summary>
public interface ISeamDoorway
{
    SeamPhase Phase { get; }

    /// <summary>
    ///     True while the crack in the wall glows. It glows only while shut: once open, the opening's own thin edge is
    ///     all that glows.
    /// </summary>
    bool GlowShown { get; }

    /// <summary>True while the doorway stands open: its door is open and the wall across it is not solid.</summary>
    bool IsOpen { get; }

    /// <summary>How many times the player has been moved through the doorway.</summary>
    int CrossingCount { get; }

    /// <summary>
    ///     True once the player has been moved through this doorway on the current save; from then on the seam no
    ///     longer needs a special card in hand.
    /// </summary>
    bool PassedThrough { get; }

    /// <summary>Takes the saved <see cref="PassedThrough" />; anything but true reads as not passed.</summary>
    void Restore(object? saved);

    /// <summary>
    ///     True when the doorway is always open, or the player is in the backoffice with a special card in hand or
    ///     after passing through it on this save.
    /// </summary>
    bool IsTriggered(bool alwaysOpen, bool inBackoffice, IEnumerable<CardSignature> carried);

    /// <summary>
    ///     Moves to the phase for how far the player stands, horizontally, from the seam. True when the phase changed,
    ///     so the glow, the plug and the door have to follow.
    /// </summary>
    bool Advance(bool triggered, Vector3 playerOffset, float openRange, float closeRange);

    /// <summary>
    ///     The doorway the far side shows through, or null when nothing shows: there is no way out, or the door is not
    ///     visible. The picture so appears as the door widens and is gone once it has shut.
    /// </summary>
    DoorwayPassage? Passage(Transform3D entry, Transform3D? wayOut, bool doorVisible, DoorwayOpening opening);

    /// <summary>The door's move, or null when an animated move would go where it already is.</summary>
    DoorMove? MoveDoor(bool open, bool animate);

    /// <summary>
    ///     Watches the player's eye and says whether to move them now. Only a player who came from the room side, with
    ///     the door open, goes through. <paramref name="eyeDepth" /> is positive while the eye is in front of the
    ///     doorway's plane.
    /// </summary>
    bool WantsCrossing(float eyeDepth, Transform3D doorway, Vector3 eye, DoorwayOpening opening);

    /// <summary>
    ///     Moves the player through, or null when there is no way out or no room to land. <paramref name="fits" /> says
    ///     whether the player's shape is clear of everything at a spot.
    /// </summary>
    SeamCrossing? Cross(Transform3D entry, Transform3D? wayOut, Transform3D player, Vector3 velocity,
        Func<Vector3, bool> fits);
}
