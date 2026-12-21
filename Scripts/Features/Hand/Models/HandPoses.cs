using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The default layout of the hand (the reset values of its exports) and where its items lie, in the hand anchor's
///     frame: the poses of carried boxes and piles, of cards laid for a drop, and the points an item set down goes to.
/// </summary>
public static class HandPoses
{
    /// <summary>The layer a card gets back when it leaves the hand.</summary>
    public const uint CardCollisionLayer = 2;

    /// <summary>How far in front of the hand anchor the cards lie while a drop is being aimed.</summary>
    public const float HoldDistance = 1f;

    /// <summary>Distance from the point the fan turns about (straight below the middle item) to each item.</summary>
    public const float FanRadius = 0.8f;

    /// <summary>Angle between the outermost items once the hand holds <see cref="FanFillCount" /> or more.</summary>
    public const float FanSpreadDegrees = 50f;

    /// <summary>How many items it takes to fill the spread (see <see cref="Card.Models.HandFan" />).</summary>
    public const int FanFillCount = 10;

    /// <summary>
    ///     The clear gap between a held item's face and the back of the item on top of it, so no two items ever lie
    ///     at the same depth or cut into each other.
    /// </summary>
    public const float FanGap = 0.002f;

    /// <summary>How far the front item, the top of the stack, stands out of the fan, along its own lean.</summary>
    public const float FrontRaise = 0.1f;

    /// <summary>How far in front of the camera Q sets the front item down.</summary>
    public const float PutDownDistance = 1.5f;

    /// <summary>The radius of the player's capsule (Scenes/Components/player.tscn).</summary>
    public const float PlayerRadius = 0.5f;

    /// <summary>The room left past <see cref="PlayerRadius" />, so an item set down settles clear.</summary>
    public const float PlayerClearance = 0.05f;

    /// <summary>Where the middle of the held fan sits, in the hand anchor's frame.</summary>
    public static readonly Vector3 FanCenter = new(0.5f, -0.55f, -1.4f);

    /// <summary>Where a booster box or a cardboard box is carried, level, in the hand anchor's frame.</summary>
    public static readonly Vector3 BoxHoldOffset = new(0.5f, -0.4f, -1.2f);

    // A carried pile is carried level and low in the view, whatever its size: its near rim this far in front of the
    // eye and its top this many degrees below the middle of the view, so the room stays in sight above it. The look
    // decides these values (#690).
    private const float PileHoldGap = 0.5f;
    private const float PileTopBelowDegrees = 20f;

    // A pile set down keeps its rim this far from the eye's line down, past the player's 0.5 m capsule, so a big pile
    // never comes down on the player.
    private const float PileSetDownGap = 0.8f;

    /// <summary>
    ///     Where an item of the hand lies: a carried pile level and low in the view, a carried box at
    ///     <paramref name="boxOffset" />, and any other item at <paramref name="fanPose" />, its pose in the fan.
    /// </summary>
    public static Transform3D PoseOf(HeldItem item, Transform3D fanPose, Vector3 boxOffset) => item.Kind switch
    {
        HeldKind.Pile => PileHoldPose(item.PileCards),
        _ when HandRules.IsExclusive(item) => new Transform3D(Basis.Identity, boxOffset),
        _ => fanPose
    };

    /// <summary>
    ///     Where a pile of <paramref name="count" /> cards is carried, in the hand anchor's frame: level, straight
    ///     ahead, its near rim <see cref="PileHoldGap" /> in front of the eye and its top
    ///     <see cref="PileTopBelowDegrees" /> below the middle of the view.
    /// </summary>
    public static Transform3D PileHoldPose(int count)
    {
        var ahead = PileHoldGap + CardBundleRules.PileRadius(count);
        var top = ahead * MathF.Tan(PileTopBelowDegrees * MathF.PI / 180f);
        return new Transform3D(Basis.Identity, new Vector3(0f, -top - CardBundleRules.PileHeight(count), -ahead));
    }

    /// <summary>
    ///     The front item's pose standing out of the fan by <paramref name="raise" /> along its own lean:
    ///     <paramref name="top" /> is its pose in the fan and <paramref name="facingCamera" /> the turn that stands a
    ///     card up facing the camera, so the lean is what the fan added to that turn.
    /// </summary>
    public static Transform3D Raised(Transform3D top, Basis facingCamera, float raise)
    {
        var lean = (top.Basis * facingCamera.Inverse()) * Vector3.Up;
        return new Transform3D(top.Basis, top.Origin + lean * raise);
    }

    /// <summary>
    ///     How far a held item is drawn behind and ahead of its origin along its own up axis, from the heights along
    ///     that axis of every corner of what it draws. An item that draws nothing reaches nowhere.
    /// </summary>
    public static HeldSlab SlabOf(IEnumerable<float> heights)
    {
        var all = heights.ToList();
        return all.Count == 0 ? new HeldSlab(0f, 0f) : new HeldSlab(-all.Min(), all.Max());
    }

    /// <summary>
    ///     The poses of the items with <paramref name="slabs" />, the bottom of the stack first, in
    ///     <paramref name="fan" />: the bottom item leftmost and the top item, the front, at the right end. Each item
    ///     lies in front of the one under it by the reach of both and <paramref name="gap" />
    ///     (<see cref="HandStackDepth" />), so it is drawn over every item under it. The top item lies at the fan's own
    ///     depth and the items under it further back, so the top stays in view however many items the hand holds, and
    ///     it also stands out along its own lean by <paramref name="raise" />.
    /// </summary>
    public static Transform3D[] FanPoses(CardFan fan, IReadOnlyList<HeldSlab> slabs, float gap, float raise)
    {
        var depths = HandStackDepth.Of(slabs, gap);
        var poses = new Transform3D[depths.Length];
        for (var i = 0; i < depths.Length; i++)
            poses[i] = fan.Pose(i, depths.Length, depths[i]);
        if (depths.Length > 0)
            poses[^1] = Raised(poses[^1], CardFan.FacingCamera, raise);
        return poses;
    }

    /// <summary>
    ///     Where a card that leaves the hand is let go from, on the line it is released along: a card laid for a drop
    ///     lies on a line along the view through its place in the stack, a hanging one on a line from the eye.
    /// </summary>
    public static Vector3 ReleaseFrom(bool laidForDrop, Vector3 card, Transform3D eye, float holdDistance) =>
        laidForDrop ? card + eye.Basis.Z * holdDistance : eye.Origin;

    /// <summary>
    ///     Where card <paramref name="index" /> lies while a drop is aimed: <paramref name="holdDistance" /> ahead of
    ///     the eye, face turned back along the view, each card one <paramref name="thickness" /> above the one before.
    /// </summary>
    public static Transform3D DropPose(Transform3D eye, float holdDistance, int index, float thickness)
    {
        var forward = -eye.Basis.Z;
        var yaw = MathF.Atan2(forward.X, forward.Z);
        var faceYaw = Basis.Identity.Rotated(Vector3.Up, yaw + MathF.PI);
        return new Transform3D(faceYaw, eye.Origin + forward * holdDistance + Vector3.Up * (index * thickness));
    }

    /// <summary>
    ///     Where Q sets a pile of <paramref name="count" /> cards down, seen from <paramref name="eye" />: where any
    ///     item goes, <paramref name="putDownDistance" /> along the view, moved further out along the player's heading
    ///     when its rim would come nearer the eye's line down than <see cref="PileSetDownGap" />. The gap is measured
    ///     level, so a view that looks down never brings the pile in onto the player.
    /// </summary>
    public static Vector3 PileSetDownPoint(Transform3D eye, int count, float putDownDistance) =>
        PushedOut(eye, ViewPoint(eye, putDownDistance), CardBundleRules.PileRadius(count) + PileSetDownGap);

    /// <summary>
    ///     Where Q sets down an item that reaches <paramref name="reachBack" /> from its origin towards the player,
    ///     seen from <paramref name="eye" />: where any item goes, <paramref name="putDownDistance" /> along the view,
    ///     moved further out along the player's heading when the item would come within <see cref="PlayerRadius" />
    ///     and <see cref="PlayerClearance" /> of the eye's line down. A view that looks steeply down puts that point
    ///     under the player (at 80 degrees down, 0.26 m from the player's axis), and an item set down there shoved
    ///     them (#692).
    /// </summary>
    public static Vector3 SetDownPoint(Transform3D eye, float putDownDistance, float reachBack) =>
        PushedOut(eye, ViewPoint(eye, putDownDistance), PlayerRadius + PlayerClearance + reachBack);

    /// <summary>The direction the player faces, level: the way the eye looks with its tilt taken out.</summary>
    public static Vector3 HeadingOf(Transform3D eye) => new Basis(Vector3.Up, eye.Basis.GetEuler().Y) * Vector3.Forward;

    private static Vector3 ViewPoint(Transform3D eye, float distance) => eye.Origin - eye.Basis.Z * distance;

    // The point, moved out along the heading until it lies at least nearest ahead of the eye's line down, level.
    private static Vector3 PushedOut(Transform3D eye, Vector3 at, float nearest)
    {
        var heading = HeadingOf(eye);
        var ahead = (at - eye.Origin).Dot(heading);
        return ahead >= nearest ? at : at + heading * (nearest - ahead);
    }
}
