using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The player walks the street outside the shop through PlayerController's own movement loop: it is stopped by each
/// street object where the object appears, it crosses the sidewalk, the road and the far sidewalk up to the front of a
/// building, and at every edge of the outside it is stopped by something it can see, never by an invisible wall.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class StreetWalkSceneTest
{
    private const float PlayerSpeed = 5f;
    // ASSUMPTION: a player who stops within 0.15 m of the front of an object stops where the object appears to be.
    private const float StopTolerance = 0.15f;
    private const float StandingY = 0.9f;
    private const float SidewalkZ = 14f;

    // Every object of the street that the player walks into from the sidewalk.
    private static readonly string[] StreetObjects =
    [
        "StreetLight_A", "StreetLight_B", "StreetLight_C", "StreetLight_D", "ParkBench", "RubbishBin_A",
        "RubbishBin_B", "FireHydrant", "Planter", "Tree_A", "Tree_B", "ParkedSedan", "ParkedTaxi",
    ];

    private Node3D _shop = null!;
    private CharacterBody3D _player = null!;
    private float _radius;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        _player = _shop.GetNode<CharacterBody3D>("Player");
        _radius = ((CapsuleShape3D)_player.GetNode<CollisionShape3D>("CollisionShape3D").Shape).Radius;

        // The test scene is not the current scene, so hand the scene-owned settings to the player directly.
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<IGameSettings>(_shop.GetNode<GameSettings>("Services/GameSettings"));

        AddNode(_shop);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public static void ReleaseInput()
    {
        Input.ActionRelease("ui_up");
        TestServices.Reset();
    }

    [TestCase]
    public async Task ThePlayerStopsAgainstEachStreetObjectWhereItAppears()
    {
        using var clock = FastClock.Start();
        foreach (var name in StreetObjects)
        {
            var slot = _shop.GetNode<ShopArtSlot>($"Neighbourhood/Props/{name}");
            var shown = ShownBox(slot);
            var front = FrontAtBodyHeight(slot);
            var x = slot.GlobalPosition.X;
            await PlaceAt(new Vector2(x, SidewalkZ));

            var walk = await WalkTo(new Vector2(x, shown.End.Z + 1.5f));

            AssertThat(walk.Arrived).OverrideFailureMessage($"the player walked through {name}").IsFalse();
            // The capsule's front touches the front of what the player sees at its own height.
            var gap = front - (_player.GlobalPosition.Z + _radius);
            AssertThat(gap is >= -StopTolerance and <= StopTolerance)
                .OverrideFailureMessage($"the player stopped {gap:F2} m from the front of {name}")
                .IsTrue();
        }
    }

    [TestCase]
    public async Task ThePlayerCrossesTheRoadAndStopsAgainstTheFrontOfABuilding()
    {
        using var clock = FastClock.Start();
        await PlaceAt(new Vector2(18.05f, 10f));

        // Out of the road door, over the sidewalk, across the road, up onto the far sidewalk.
        Vector2[] route = [new(18.05f, 14.5f), new(20.5f, 14.5f), new(20.5f, 26f)];
        foreach (var waypoint in route)
        {
            var walk = await WalkTo(waypoint);
            AssertThat(walk.Arrived).OverrideFailureMessage($"the player did not reach {waypoint}").IsTrue();
            AssertThat(_player.GlobalPosition.Y > WorldLimits.FallLimitY).IsTrue();
        }

        // The far sidewalk is the kerb's height above the road.
        AssertThat(_player.GlobalPosition.Y > StandingY + 0.1f)
            .OverrideFailureMessage($"the player stands at {_player.GlobalPosition.Y:F2}, not on the far sidewalk")
            .IsTrue();

        var toTheShops = await WalkTo(new Vector2(20.5f, 31f));

        AssertThat(toTheShops.Arrived).OverrideFailureMessage("the player walked into the building").IsFalse();
        var front = BuildingFrontAt(20.5f);
        AssertThat(Mathf.Abs(front - (_player.GlobalPosition.Z + _radius)) <= StopTolerance)
            .OverrideFailureMessage(
                $"the player stopped at z {_player.GlobalPosition.Z:F2}, building front at {front:F2}")
            .IsTrue();
    }

    [TestCase]
    public async Task AtEveryEdgeOfTheOutsideTheStreetIsClosedByWhatThePlayerSees()
    {
        using var clock = FastClock.Start();
        foreach (var edge in Edges())
        {
            await PlaceAt(edge.From);

            var walk = await WalkTo(edge.To);

            AssertThat(walk.Arrived).OverrideFailureMessage($"nothing stops the player at {edge.Name}").IsFalse();
            var stopped = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
            var travelled = (edge.To - edge.From).Normalized();
            var wall = SolidAhead(travelled);
            AssertThat(wall).OverrideFailureMessage($"the player stopped at {edge.Name} with nothing solid ahead")
                .IsNotNull();
            var shown = ShownBy(wall!);
            AssertThat(shown.Count)
                .OverrideFailureMessage($"{wall!.GetPath()} stops the player at {edge.Name} but shows nothing itself")
                .IsGreaterEqual(1);
            var gap = FaceGap(shown, travelled);
            AssertThat(gap is >= -StopTolerance and <= StopTolerance)
                .OverrideFailureMessage($"the player stopped {gap:F2} m from {wall!.GetPath()}'s face at {edge.Name}")
                .IsTrue();
            AssertThat(stopped.DistanceTo(edge.From) > 1f)
                .OverrideFailureMessage($"the player cannot even leave {edge.From} towards {edge.Name}")
                .IsTrue();
        }
    }

    private static IEnumerable<Edge> Edges()
    {
        // Along the sidewalk, the road and the far sidewalk to each end of the street.
        yield return new Edge("the west end of the sidewalk", new Vector2(-26f, SidewalkZ),
            new Vector2(-40f, SidewalkZ));
        yield return new Edge("the west end of the road", new Vector2(-27f, 20.5f), new Vector2(-40f, 20.5f));
        yield return new Edge("the west end of the far sidewalk", new Vector2(-27f, 26f), new Vector2(-40f, 26f));
        yield return new Edge("the east end of the sidewalk", new Vector2(35f, SidewalkZ), new Vector2(50f, SidewalkZ));
        yield return new Edge("the east end of the road", new Vector2(36f, 20.5f), new Vector2(50f, 20.5f));
        yield return new Edge("the east end of the far sidewalk", new Vector2(36f, 26f), new Vector2(50f, 26f));
        // Off the sidewalk towards the neighbours' yards, left of the shop and right of it.
        yield return new Edge("the left neighbour's yard", new Vector2(-20f, SidewalkZ), new Vector2(-20f, 8f));
        yield return new Edge("the strip beside the expansion lot", new Vector2(-12f, SidewalkZ),
            new Vector2(-12f, 8f));
        yield return new Edge("the right neighbour's yard", new Vector2(31f, SidewalkZ), new Vector2(31f, 8f));
        // Across the street, into the first, a middle and the last building of the row.
        foreach (var x in new[] { -27f, 4f, 22f, 35f })
            yield return new Edge($"the buildings across the road at x {x}", new Vector2(x, 26f), new Vector2(x, 31f));
    }

    private readonly record struct Edge(string Name, Vector2 From, Vector2 To);

    // The z of the front of the one building whose width spans x.
    private float BuildingFrontAt(float x) =>
        SceneNodes.Require(_shop, "Neighbourhood/Facades").GetChildren().OfType<ShopArtSlot>()
            .Select(ShownBox)
            .Single(box => box.Position.X < x && box.End.X > x)
            .Position.Z;

    private async Task PlaceAt(Vector2 spot)
    {
        _player.GlobalPosition = new Vector3(spot.X, StandingY + 0.1f, spot.Y);
        _player.Velocity = Vector3.Zero;
        await BoundedWait.SyncPhysicsFrames(6);
    }

    private Task<WalkResult> WalkTo(Vector2 target)
    {
        var from = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        var frames = Mathf.CeilToInt(from.DistanceTo(target) / PlayerSpeed * Engine.PhysicsTicksPerSecond) + 90;
        return PlayerWalker.WalkTo(_player, target, frames);
    }

    // What the player would touch next: the body in front of its chest, a hand's width away.
    private Node? SolidAhead(Vector2 direction)
    {
        var from = _player.GlobalPosition;
        var to = from + new Vector3(direction.X, 0f, direction.Y) * (_radius + 0.3f);
        var query = PhysicsRayQueryParameters3D.Create(from, to, exclude: [_player.GetRid()]);
        var hit = _shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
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
        var front = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z) + direction * _radius;
        return (near - front).Dot(direction);
    }

    // The nearest z that any part of the slot's art reaches at the player's body height (a lamp head or an awning
    // above it does not stop the player), so the point where the player stops is compared with what it sees there.
    private static float FrontAtBodyHeight(ShopArtSlot slot)
    {
        // ASSUMPTION: the player's capsule (1.8 m tall) meets what it can touch between 0.1 m and 1.7 m above its feet.
        const float Low = 0.1f;
        const float High = 1.7f;
        var front = float.MaxValue;
        foreach (var mesh in SceneNodes.VisibleVisuals(slot).OfType<MeshInstance3D>().Where(m => m.Mesh != null))
        {
            for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
            {
                var vertices = mesh.Mesh.SurfaceGetArrays(surface)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                foreach (var vertex in vertices)
                {
                    var world = mesh.GlobalTransform * vertex;
                    if (world.Y is >= Low and <= High)
                        front = Mathf.Min(front, world.Z);
                }
            }
        }

        AssertThat(front < float.MaxValue).OverrideFailureMessage($"{slot.GetPath()} shows nothing at body height")
            .IsTrue();
        return front;
    }

    private static Aabb ShownBox(ShopArtSlot slot)
    {
        var visuals = SceneNodes.VisibleVisuals(slot).OfType<GeometryInstance3D>().ToList();
        AssertThat(visuals.Count).OverrideFailureMessage($"{slot.GetPath()} shows nothing").IsGreaterEqual(1);
        return visuals.Select(v => v.GlobalTransform * v.GetAabb()).Aggregate((total, next) => total.Merge(next));
    }
}
