using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Utilities;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     Where a body the player lets go of comes to lie: where it was meant to, or whole just in front of a wall or a
///     piece of furniture that stands nearer along the line of sight, so it lands on the player's side of it. Loose
///     items (rigid bodies) never stop it, and nor does a shelf it is aimed into that would take it there.
/// </summary>
internal static class SightStop
{
    private const uint WorldLayer = 1;

    // The gap left between the body and what stopped it.
    private const float Clearance = 0.01f;

    /// <summary>Where <paramref name="body" /> goes when set down that far ahead of the eye.</summary>
    public static Vector3 Ahead(Node3D eye, RigidBody3D body, float distance) =>
        LetGo(eye, body, eye.GlobalPosition, eye.GlobalPosition - eye.GlobalBasis.Z * distance);

    /// <summary>
    ///     Where <paramref name="body" /> goes when Q sets it down <paramref name="distance" /> ahead of the eye: as
    ///     <see cref="Ahead" />, but never in the player's body. A view that looks steeply down puts that point under
    ///     the player, so the body is moved out along their heading until all of it lies clear of them
    ///     (<see cref="HandPoses.SetDownPoint" />). A body turned to lie <paramref name="level" /> is measured as it
    ///     lies; any other may land any way up, so it is measured as far round as its farthest corner.
    /// </summary>
    public static Vector3 SetDownAhead(Node3D eye, RigidBody3D body, float distance, bool level)
    {
        if (eye is not Camera3D camera)
            return Ahead(eye, body, distance);

        // ASSUMPTION: the eye hangs on the player's upright axis, as it does under the player's head (Risk Low).
        var view = camera.GlobalTransform;
        var heading = HandPoses.HeadingOf(view);
        var origin = view.Origin - view.Basis.Z * distance;
        var reach = CornersOf(body, new Transform3D(body.GlobalBasis, origin))
            .Select(corner => level ? (origin - corner).Dot(heading) : corner.DistanceTo(origin))
            .Append(0f).Max();
        return LetGo(camera, body, view.Origin, HandPoses.SetDownPoint(view, distance, reach));
    }

    /// <summary>
    ///     Where <paramref name="body" />, turned as it is now and meant to lie at <paramref name="to" />, goes.
    ///     While something solid is on the line from <paramref name="from" />, that is back along the line until every
    ///     collision shape of the body is in front of it, and the body then passes through the player
    ///     (<see cref="PlayerPassThrough" />). Only an eye that is a camera, the player's, is stopped.
    /// </summary>
    public static Vector3 LetGo(Node3D eye, RigidBody3D body, Vector3 from, Vector3 to)
    {
        if (eye is not Camera3D camera)
            return to;

        var stopped = Before(camera, body, from, new Transform3D(body.GlobalBasis, to));
        if (!stopped.IsEqualApprox(to))
            PlayerPassThrough.Start(body, camera);
        return stopped;
    }

    // The pose's position pulled back short of the first solid thing on the line, or as it is when in front of it.
    private static Vector3 Before(Camera3D eye, RigidBody3D body, Vector3 from, Transform3D at)
    {
        var along = at.Origin - from;
        if (along.IsZeroApprox())
            return at.Origin;

        var corners = CornersOf(body, at);
        var direction = along.Normalized();
        var reach = corners.Select(corner => (corner - at.Origin).Dot(direction)).Append(0f).Max();
        var end = at.Origin + direction * (reach + Clearance);
        if (FirstSolid(eye, from, end, SeatsTaking(eye, body, at)) is not { } surface)
            return at.Origin;

        // How far the body's nearest point is in front of the surface, and how fast the line closes in on it.
        var room = corners.Append(at.Origin).Min(corner => (corner - surface.Point).Dot(surface.Normal));
        var closing = -along.Dot(surface.Normal);
        return room >= Clearance || closing <= 0f
            ? at.Origin
            : from + along * Mathf.Max(0f, 1f - (Clearance - room) / closing);
    }

    // The corners, in world space, of the box round each collision shape of the body as it would lie at the pose.
    private static List<Vector3> CornersOf(Node body, Transform3D at)
    {
        var corners = new List<Vector3>();
        foreach (var node in body.GetChildren().OfType<CollisionShape3D>().Where(node => node.Shape != null))
        {
            var bounds = node.Shape.GetDebugMesh().GetAabb();
            var pose = at * node.Transform;
            corners.AddRange(Enumerable.Range(0, 8).Select(i => pose * bounds.GetEndpoint(i)));
        }

        return corners;
    }

    // Where the line first meets something solid and the way that surface faces, or null when nothing stands on it.
    private static Surface? FirstSolid(Camera3D eye, Vector3 from, Vector3 to, IEnumerable<Rid> passable)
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
                return new Surface(hit["position"].AsVector3(), hit["normal"].AsVector3());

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

    private readonly record struct Surface(Vector3 Point, Vector3 Normal);
}
