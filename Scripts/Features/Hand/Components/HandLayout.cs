using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     The default layout of the hand (the reset values of <see cref="Hand" />'s exports) and the poses it gives its
///     items, in the hand anchor's frame.
/// </summary>
internal static class HandLayout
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

    private static readonly Dictionary<string, Variant> Defaults = new()
    {
        [nameof(Hand.CardCollisionLayerExport)] = CardCollisionLayer,
        [nameof(Hand.HoldDistance)] = HoldDistance,
        [nameof(Hand.FanCenter)] = FanCenter,
        [nameof(Hand.FanRadius)] = FanRadius,
        [nameof(Hand.FanSpreadDegrees)] = FanSpreadDegrees,
        [nameof(Hand.FanFillCount)] = FanFillCount,
        [nameof(Hand.FanGap)] = FanGap,
        [nameof(Hand.FrontRaise)] = FrontRaise,
        [nameof(Hand.PutDownDistance)] = PutDownDistance,
        [nameof(Hand.BoxHoldOffset)] = BoxHoldOffset,
    };

    /// <summary>
    ///     Where a pile of <paramref name="count" /> cards is carried, in the hand anchor's frame: level, straight
    ///     ahead, its near rim <see cref="PileHoldGap" /> in front of the eye and its top
    ///     <see cref="PileTopBelowDegrees" /> below the middle of the view.
    /// </summary>
    public static Transform3D PileHoldPose(int count)
    {
        var ahead = PileHoldGap + CardBundleRules.PileRadius(count);
        var top = ahead * Mathf.Tan(Mathf.DegToRad(PileTopBelowDegrees));
        return new Transform3D(Basis.Identity, new Vector3(0f, -top - CardBundleRules.PileHeight(count), -ahead));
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

    /// <summary>The reset value of one of <see cref="Hand" />'s layout exports; false for any other property.</summary>
    public static bool TryDefault(StringName property, out Variant value) =>
        Defaults.TryGetValue(property.ToString(), out value);

    /// <summary>
    ///     The poses of <paramref name="items" />, the bottom of the stack first, in the fan: the bottom item leftmost
    ///     and the top item, the front, at the right end. Each item lies in front of the one under it by the reach of
    ///     both (<see cref="SlabOf" />) and <paramref name="gap" /> (<see cref="HandStackDepth" />), so it is drawn
    ///     over every item under it. The top item lies at the fan's own depth and the items under it further back, so
    ///     the top stays in view however many items the hand holds, and it also stands out along its own lean by
    ///     <paramref name="raise" />.
    /// </summary>
    public static Transform3D[] FanPoses(CardFan fan, IReadOnlyList<Node3D> items, float gap, float raise)
    {
        var depths = HandStackDepth.Of(items.Select(SlabOf).ToList(), gap);
        var poses = new Transform3D[items.Count];
        for (var i = 0; i < items.Count; i++)
            poses[i] = fan.Pose(i, items.Count, depths[i]);
        if (items.Count == 0)
            return poses;

        var top = poses[^1];
        var lean = (top.Basis * CardFan.FacingCamera.Inverse()) * Vector3.Up;
        poses[^1] = new Transform3D(top.Basis, top.Origin + lean * raise);
        return poses;
    }

    /// <summary>
    ///     How far <paramref name="body" /> is drawn behind and ahead of its origin along its own up axis, which its
    ///     face looks out on: the span of every shown mesh and label under it. That is what the stack spaces, since a
    ///     card's text stands about 3.5 mm out of its face, past its collision box. A hidden part, such as an aim
    ///     highlight, takes no room, and a body that draws nothing reaches nowhere.
    /// </summary>
    public static HeldSlab SlabOf(Node3D body)
    {
        var low = float.MaxValue;
        var high = float.MinValue;
        foreach (var (part, toBody) in ShownParts(body, Transform3D.Identity))
        {
            var bounds = part.GetAabb();
            for (var corner = 0; corner < 8; corner++)
            {
                var y = (toBody * bounds.GetEndpoint(corner)).Y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
        }

        return low <= high ? new HeldSlab(-low, high) : new HeldSlab(0f, 0f);
    }

    // Every shown mesh and label under node, with the transform from its frame into the body's, where toBody is the
    // transform from node's own frame into the body's. A hidden node hides all of its children too.
    // ASSUMPTION: a part that is hidden when the item is laid out stays hidden while it is held (Risk Low). The aim
    // highlights are the hidden parts, and a held body is off every collision layer, so nothing aims at it.
    private static IEnumerable<(GeometryInstance3D Part, Transform3D ToBody)> ShownParts(Node node, Transform3D toBody)
    {
        foreach (var child in node.GetChildren().OfType<Node3D>())
        {
            if (!child.Visible)
                continue;

            var toChild = toBody * child.Transform;
            if (child is GeometryInstance3D part)
                yield return (part, toChild);
            foreach (var inner in ShownParts(child, toChild))
                yield return inner;
        }
    }

    /// <summary>Lays <paramref name="cards" /> for a drop, each at its <see cref="DropPose" />.</summary>
    public static void LayForDrop(IReadOnlyList<RigidBody3D> cards, Transform3D eye, float holdDistance)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            var thickness = cards[i].GetNode("Designer").Get("Thickness").AsSingle();
            cards[i].GlobalTransform = DropPose(eye, holdDistance, i, thickness);
        }
    }

    /// <summary>
    ///     Where card <paramref name="index" /> lies while a drop is aimed: <paramref name="holdDistance" /> ahead of
    ///     the eye, face turned back along the view, each card one <paramref name="thickness" /> above the one before.
    /// </summary>
    public static Transform3D DropPose(Transform3D eye, float holdDistance, int index, float thickness)
    {
        var forward = -eye.Basis.Z;
        var yaw = Mathf.Atan2(forward.X, forward.Z);
        var faceYaw = Basis.Identity.Rotated(Vector3.Up, yaw + Mathf.DegToRad(180));
        return new Transform3D(faceYaw, eye.Origin + forward * holdDistance + Vector3.Up * (index * thickness));
    }
}
