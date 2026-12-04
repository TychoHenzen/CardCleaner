using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Utilities;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     Where a body the player lets go of comes to lie: where it was meant to, unless something solid the player cannot
///     walk through stands nearer along the line of sight, a wall or a piece of furniture. Then it lies just in front
///     of that, whole, on the player's side, and passes through the player until it is clear of them
///     (<see cref="PlayerPassThrough" />). Loose items are rigid bodies and never stop it. A shelf the body is aimed
///     into, one of whose seats would take it there, does not stop it either, so a drop onto a shelf still lands on it.
/// </summary>
internal static class SightStop
{
    private const uint WorldLayer = 1;

    // The gap left between the body and what stopped it.
    private const float Clearance = 0.01f;

    /// <summary>
    ///     The pose <paramref name="body" />, meant to lie at <paramref name="at" />, is to be let go of in. When
    ///     something solid stands on the line from <paramref name="from" />, the pose is pulled back along that line as
    ///     far as it takes for every collision shape of the body to stay in front of it, and the body starts passing
    ///     through the player.
    /// </summary>
    public static Transform3D LetGo(Camera3D eye, RigidBody3D body, Vector3 from, Transform3D at)
    {
        var stopped = Before(eye, body, from, at);
        if (!stopped.Origin.IsEqualApprox(at.Origin))
            PlayerPassThrough.Start(body, eye);
        return stopped;
    }

    // The pose pulled back short of the first solid thing on the line, or the pose itself when it is in front of it.
    private static Transform3D Before(Camera3D eye, RigidBody3D body, Vector3 from, Transform3D at)
    {
        var along = at.Origin - from;
        if (along.IsZeroApprox())
            return at;

        var corners = CornersOf(body, at);
        var direction = along.Normalized();
        var reach = corners.Select(corner => (corner - at.Origin).Dot(direction)).Append(0f).Max();
        if (FirstSolid(eye, from, at.Origin + direction * (reach + Clearance), SeatsTaking(eye, body, at))
            is not var (point, normal))
            return at;

        var room = corners.Select(corner => (corner - point).Dot(normal)).Append((at.Origin - point).Dot(normal)).Min();
        var closing = -along.Dot(normal);
        if (room >= Clearance || closing <= 0f)
            return at;

        var kept = Mathf.Max(0f, 1f - (Clearance - room) / closing);
        return new Transform3D(at.Basis, from + along * kept);
    }

    // The corners, in world space, of the box round each collision shape of the body as it would lie at the pose.
    private static List<Vector3> CornersOf(Node body, Transform3D at)
    {
        var corners = new List<Vector3>();
        foreach (var node in body.GetChildren().OfType<CollisionShape3D>())
        {
            if (node.Shape == null)
                continue;

            var bounds = node.Shape.GetDebugMesh().GetAabb();
            var pose = at * node.Transform;
            corners.AddRange(Enumerable.Range(0, 8).Select(i => pose * bounds.GetEndpoint(i)));
        }

        return corners;
    }

    // Where the line first meets something solid and the way that surface faces, or null when nothing stands on it.
    private static (Vector3 Point, Vector3 Normal)? FirstSolid(Camera3D eye, Vector3 from, Vector3 to,
        IEnumerable<Rid> passable)
    {
        var exclude = CameraRay.OwnBodies(eye);
        exclude.AddRange(passable);
        var space = eye.GetWorld3D().DirectSpaceState;
        while (true)
        {
            var hit = space.IntersectRay(new PhysicsRayQueryParameters3D
            {
                From = from,
                To = to,
                CollisionMask = WorldLayer,
                Exclude = exclude,
            });
            if (hit.Count == 0)
                return null;
            if (hit["collider"].Obj is not RigidBody3D)
                return (hit["position"].AsVector3(), hit["normal"].AsVector3());

            exclude.Add(hit["rid"].AsRid());
        }
    }

    // The bodies of the shelves (or other holders of seats) that would take the body where it is aimed: every
    // collision body a seat hangs under, for each seat whose trigger the body would lie in and that takes it.
    private static List<Rid> SeatsTaking(Camera3D eye, Node3D body, Transform3D at)
    {
        var holders = new List<Rid>();
        if (DeckSlot.StockOf(body) is not { } stock)
            return holders;

        var space = eye.GetWorld3D().DirectSpaceState;
        foreach (var node in body.GetChildren().OfType<CollisionShape3D>())
        {
            var query = new PhysicsShapeQueryParameters3D
            {
                Shape = node.Shape,
                Transform = at * node.Transform,
                CollideWithAreas = true,
                CollideWithBodies = false,
            };
            foreach (var hit in space.IntersectShape(query))
            {
                if (hit["collider"].Obj is Area3D area && area.GetParent() is DeckSlot seat
                    && (seat.GetParent() is ShelfLevel level ? level.CanTake(stock) : seat.CanTake(stock)))
                    holders.AddRange(BodiesOver(seat));
            }
        }

        return holders;
    }

    private static IEnumerable<Rid> BodiesOver(Node node)
    {
        for (var parent = node.GetParent(); parent != null; parent = parent.GetParent())
        {
            if (parent is CollisionObject3D body)
                yield return body.GetRid();
        }
    }
}
