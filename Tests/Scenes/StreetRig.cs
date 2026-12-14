using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The real player in the shop scene, driven through PlayerController's own movement loop around the street outside:
/// placed on the ground or on a roof, walked or jumped towards a point, and judged by what it stops against. A body
/// that stops it must show a mesh of its own with the player's capsule at its face, so nothing invisible stops anyone.
/// </summary>
public sealed class StreetRig(Node3D shop, CharacterBody3D player)
{
    public const float PlayerSpeed = 5f;
    public const float StandingY = 0.9f;

    // ASSUMPTION: a player who stops within 0.15 m of the face of an object stops where the object appears to be.
    public const float StopTolerance = 0.15f;

    /// <summary>The side of the square block that <see cref="AddPerch" /> stands up.</summary>
    public const float PerchSize = 3f;

    // ASSUMPTION: a player who stands on the grass (top at y -0.05) or a sidewalk keeps its feet within 0.2 m of y 0.
    private const float GroundSlack = 0.2f;

    // ASSUMPTION: a jump walk that gains under half a metre in 2 s of game time has been stopped by a wall.
    private const float StallSeconds = 2f;

    // A jump lasts 2 s from the ground, and the last press of a jump walk still starts one after it ends.
    private const float LandingSeconds = 2.5f;
    private const float PastTheBoundary = 3f;

    public CharacterBody3D Player => player;

    public float Radius { get; } = ((CapsuleShape3D)player.GetNode<CollisionShape3D>("CollisionShape3D").Shape).Radius;

    public static Aabb ShownBox(ShopArtSlot slot)
    {
        var visuals = SceneNodes.VisibleVisuals(slot).OfType<GeometryInstance3D>().ToList();
        AssertThat(visuals.Count).OverrideFailureMessage($"{slot.GetPath()} shows nothing").IsGreaterEqual(1);
        return visuals.Select(v => v.GlobalTransform * v.GetAabb()).Aggregate((total, next) => total.Merge(next));
    }

    public async Task PlaceAt(Vector2 spot)
    {
        player.GlobalPosition = new Vector3(spot.X, StandingY + 0.1f, spot.Y);
        player.Velocity = Vector3.Zero;
        await BoundedWait.SyncPhysicsFrames(6);
    }

    /// <summary>Stands the player on the highest solid surface under a point on the ground plane.</summary>
    public async Task PlaceOn(Vector2 spot)
    {
        var top = new Vector3(spot.X, 60f, spot.Y);
        var query = PhysicsRayQueryParameters3D.Create(top, top with { Y = -3f }, exclude: [player.GetRid()]);
        var hit = shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        AssertThat(hit.Count).OverrideFailureMessage($"nothing solid stands under {spot}").IsGreater(0);

        player.GlobalPosition = new Vector3(spot.X, hit["position"].AsVector3().Y + StandingY + 0.1f, spot.Y);
        player.Velocity = Vector3.Zero;
        await BoundedWait.SyncPhysicsFrames(6);
    }

    /// <summary>A solid block as high as the given top, standing on the ground with its middle at the spot.</summary>
    public async Task AddPerch(Vector2 spot, float top)
    {
        var perch = new StaticBody3D { Name = "Perch", Position = new Vector3(spot.X, 0f, spot.Y) };
        perch.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(PerchSize, top + 1f, PerchSize) },
            Position = new Vector3(0f, (top - 1f) / 2f, 0f),
        });
        shop.AddChild(perch);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    public Task<WalkResult> WalkTo(Vector2 target)
    {
        var frames = Mathf.CeilToInt(Flat().DistanceTo(target) / PlayerSpeed * Engine.PhysicsTicksPerSecond) + 90;
        return PlayerWalker.WalkTo(player, target, frames);
    }

    /// <summary>The ground plane inside the four walls of the boundary: their inner faces, as x and z.</summary>
    public Rect2 InsideTheBoundary()
    {
        Aabb Wall(string name) =>
            ShownBox((MeshInstance3D)SceneNodes.Require(shop, $"Neighbourhood/Boundary/{name}/Mesh"));

        var west = Wall("WallWest").End.X;
        var east = Wall("WallEast").Position.X;
        var north = Wall("WallNorth").End.Z;
        var south = Wall("WallSouth").Position.Z;
        return new Rect2(west, north, east - west, south - north);
    }

    /// <summary>
    /// Jumps from where the player stands towards the boundary, again at every landing, and checks that the player
    /// ends against a wall of the boundary, inside it, and never below the ground.
    /// </summary>
    public async Task JumpAndAssertAgainstTheBoundary(string what, Vector2 travelled)
    {
        var inside = InsideTheBoundary();
        var start = Flat();
        var reach = travelled.X > 0.5f ? inside.End.X - start.X
            : travelled.X < -0.5f ? start.X - inside.Position.X
            : travelled.Y > 0.5f ? inside.End.Y - start.Y
            : start.Y - inside.Position.Y;
        var target = start + travelled * (reach + PastTheBoundary);
        var frames = StepsFor((reach + PastTheBoundary) / PlayerSpeed * 2f + StallSeconds);

        var walk = await PlayerWalker.JumpTo(player, target, frames, StepsFor(StallSeconds));
        await BoundedWait.SyncPhysicsFrames(StepsFor(LandingSeconds));

        AssertThat(walk.Arrived).OverrideFailureMessage($"{what} got the player through the boundary").IsFalse();
        AssertThat(walk.MinY - StandingY > -GroundSlack)
            .OverrideFailureMessage($"{what} dropped the player to y {walk.MinY - StandingY:F2}, below the ground")
            .IsTrue();
        AssertThat(inside.HasPoint(Flat()))
            .OverrideFailureMessage($"{what} ended at {Flat()}, outside the boundary {inside}")
            .IsTrue();
        var wall = AssertStoppedAtAVisibleFace(what, travelled);
        AssertThat(wall.GetPath().ToString().Contains("/Neighbourhood/Boundary/"))
            .OverrideFailureMessage($"{what} ended at {wall.GetPath()}, not at a wall of the boundary")
            .IsTrue();
    }

    /// <summary>
    /// The player stands against a solid body whose own mesh shows it, with its capsule front at that mesh's face.
    /// </summary>
    public Node AssertStoppedAtAVisibleFace(string where, Vector2 travelled)
    {
        var wall = SolidAhead(travelled);
        AssertThat(wall).OverrideFailureMessage($"the player stopped at {where} with nothing solid ahead").IsNotNull();
        var shown = ShownBy(wall!);
        AssertThat(shown.Count)
            .OverrideFailureMessage($"{wall!.GetPath()} stops the player at {where} but shows nothing itself")
            .IsGreaterEqual(1);
        var gap = FaceGap(shown, travelled);
        AssertThat(gap is >= -StopTolerance and <= StopTolerance)
            .OverrideFailureMessage($"the player stopped {gap:F2} m from {wall.GetPath()}'s face at {where}")
            .IsTrue();
        return wall;
    }

    // How many physics steps a span of game time takes: a clock that runs faster raises the ticks and the time scale
    // together, so this stays the game's 60 steps a second.
    private static int StepsFor(float seconds) =>
        Mathf.CeilToInt(seconds * Engine.PhysicsTicksPerSecond / (float)Engine.TimeScale);

    private Vector2 Flat() => new(player.GlobalPosition.X, player.GlobalPosition.Z);

    // What the player would touch next: the body in front of its chest, a hand's width away.
    private Node? SolidAhead(Vector2 direction)
    {
        var from = player.GlobalPosition;
        var to = from + new Vector3(direction.X, 0f, direction.Y) * (Radius + 0.3f);
        var query = PhysicsRayQueryParameters3D.Create(from, to, exclude: [player.GetRid()]);
        var hit = shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : hit["collider"].As<Node>();
    }

    // What the player sees of the body that stops it: the meshes under the body itself, or, for a body that sits in an
    // art slot, what that slot shows. A mesh that only shares a plain parent with the body (a fence beside it) is not
    // the body's, so a wall without a mesh of its own shows nothing.
    private static List<GeometryInstance3D> ShownBy(Node body)
    {
        var own = SceneNodes.VisibleVisuals(body).OfType<GeometryInstance3D>().ToList();
        if (own.Count > 0 || body.GetParent() is not ShopArtSlot slot)
            return own;

        return SceneNodes.VisibleVisuals(slot).OfType<GeometryInstance3D>().ToList();
    }

    // How far the front of the player's capsule stands from the near face of what the player sees, along the way it
    // walked (the edges run along x or z). Negative: the capsule reaches into the shown shape.
    private float FaceGap(IEnumerable<GeometryInstance3D> shown, Vector2 direction)
    {
        var box = shown.Select(v => v.GlobalTransform * v.GetAabb()).Aggregate((total, next) => total.Merge(next));
        var near = new Vector2(
            direction.X > 0f ? box.Position.X : box.End.X, direction.Y > 0f ? box.Position.Z : box.End.Z);
        return (near - (Flat() + direction * Radius)).Dot(direction);
    }

    private static Aabb ShownBox(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.GetAabb();
}
