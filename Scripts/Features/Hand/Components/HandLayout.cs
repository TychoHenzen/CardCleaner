using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     The scene side of the hand's layout (its math is <see cref="HandPoses" />): the reset values of
///     <see cref="Hand" />'s exports, what each held body draws, and the fan it lays them in.
/// </summary>
internal static class HandLayout
{
    private static readonly Dictionary<string, Variant> Defaults = new()
    {
        [nameof(Hand.CardCollisionLayerExport)] = HandPoses.CardCollisionLayer,
        [nameof(Hand.HoldDistance)] = HandPoses.HoldDistance,
        [nameof(Hand.FanCenter)] = HandPoses.FanCenter,
        [nameof(Hand.FanRadius)] = HandPoses.FanRadius,
        [nameof(Hand.FanSpreadDegrees)] = HandPoses.FanSpreadDegrees,
        [nameof(Hand.FanFillCount)] = HandPoses.FanFillCount,
        [nameof(Hand.FanGap)] = HandPoses.FanGap,
        [nameof(Hand.FrontRaise)] = HandPoses.FrontRaise,
        [nameof(Hand.PutDownDistance)] = HandPoses.PutDownDistance,
        [nameof(Hand.BoxHoldOffset)] = HandPoses.BoxHoldOffset,
    };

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
        if (items.Count > 0)
            poses[^1] = HandPoses.Raised(poses[^1], CardFan.FacingCamera, raise);
        return poses;
    }

    /// <summary>
    ///     How far <paramref name="body" /> is drawn behind and ahead of its origin along its own up axis, which its
    ///     face looks out on: the span of every shown mesh and label under it (<see cref="HandPoses.SlabOf" />). That
    ///     is what the stack spaces, since a card's text stands about 3.5 mm out of its face, past its collision box.
    ///     A hidden part, such as an aim highlight, takes no room.
    /// </summary>
    public static HeldSlab SlabOf(Node3D body) =>
        HandPoses.SlabOf(ShownParts(body, Transform3D.Identity).SelectMany(Heights));

    private static IEnumerable<float> Heights((GeometryInstance3D Part, Transform3D ToBody) shown)
    {
        var bounds = shown.Part.GetAabb();
        for (var corner = 0; corner < 8; corner++)
            yield return (shown.ToBody * bounds.GetEndpoint(corner)).Y;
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

    /// <summary>Lays <paramref name="cards" /> for a drop, each at its <see cref="HandPoses.DropPose" />.</summary>
    public static void LayForDrop(IReadOnlyList<RigidBody3D> cards, Transform3D eye, float holdDistance)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            var thickness = cards[i].GetNode("Designer").Get("Thickness").AsSingle();
            cards[i].GlobalTransform = HandPoses.DropPose(eye, holdDistance, i, thickness);
        }
    }
}
