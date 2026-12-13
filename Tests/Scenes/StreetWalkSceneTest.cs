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
/// building, and at every edge of the outside it is stopped by something it can see, never by an invisible wall. A
/// player who jumps at an edge, from the ground or from the highest place to stand beside it, lands inside the boundary
/// and stops against a wall of it, and never falls below the ground.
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

    // ASSUMPTION: a player who stands on the grass (top at y -0.05) or a sidewalk keeps its feet within 0.2 m of y 0.
    private const float GroundSlack = 0.2f;

    // ASSUMPTION: a jump walk that gains under half a metre in 2 s of game time has been stopped by a wall.
    private const float StallSeconds = 2f;

    // A jump lasts 2 s from the ground, and the last press of a jump walk still starts one after it ends.
    private const float LandingSeconds = 2.5f;
    private const float PastTheBoundary = 3f;
    private const float PerchSize = 3f;

    private static readonly Vector2 North = Vector2.Up;
    private static readonly Vector2 South = Vector2.Down;
    private static readonly Vector2 East = Vector2.Right;
    private static readonly Vector2 West = Vector2.Left;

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
        PlayerWalker.ReleaseInput();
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
            AssertStoppedAtAVisibleFace(edge.Name, (edge.To - edge.From).Normalized());
            AssertThat(stopped.DistanceTo(edge.From) > 1f)
                .OverrideFailureMessage($"the player cannot even leave {edge.From} towards {edge.Name}")
                .IsTrue();
        }
    }

    // The player jumps again at every landing towards each edge, from the ground and over whatever low wall, hoarding
    // or shop front stands there. It ends inside the boundary against a wall of it, and never below the ground.
    [TestCase]
    public async Task JumpingTowardEveryEdgeFromTheGroundLeavesThePlayerAgainstTheBoundary()
    {
        using var clock = FastClock.Start();
        foreach (var edge in Edges())
        {
            await PlaceAt(edge.From);

            await JumpAndAssertAgainstTheBoundary($"the jump towards {edge.Name}", (edge.To - edge.From).Normalized());
        }
    }

    // The same from the highest places to stand: the roofs, the hoardings and the yard walls the ground jump can
    // reach, where a jump starts the most metres up.
    [TestCase]
    public async Task JumpingFromTheHighestPlacesToStandLeavesThePlayerAgainstTheBoundary()
    {
        using var clock = FastClock.Start();
        foreach (var perch in Perches())
        {
            foreach (var direction in perch.Directions)
            {
                await PlaceOn(perch.Spot);

                await JumpAndAssertAgainstTheBoundary($"the jump from {perch.Name} towards {direction}", direction);
            }
        }
    }

    // The boundary is built for a jump that starts as high as anything inside it can be stood on. No such place stands
    // beside a wall, so a perch as high as the tallest solid thing is set against the middle of each wall, and the
    // player jumps from its top at the wall.
    [TestCase]
    public async Task JumpingFromAsHighAsAnythingCanBeStoodOnRightAgainstAWallDoesNotClearIt()
    {
        using var clock = FastClock.Start();
        var highest = NeighbourhoodSolids.HighestTop(_shop);
        var inside = InsideTheBoundary();
        var middle = inside.GetCenter();
        (string Wall, Vector2 Spot, Vector2 Travelled)[] cases =
        [
            ("north", new Vector2(middle.X, inside.Position.Y + PerchSize / 2f), North),
            ("south", new Vector2(middle.X, inside.End.Y - PerchSize / 2f), South),
            ("west", new Vector2(inside.Position.X + PerchSize / 2f, middle.Y), West),
            ("east", new Vector2(inside.End.X - PerchSize / 2f, middle.Y), East),
        ];

        foreach (var (wall, spot, travelled) in cases)
        {
            await AddPerch(spot, highest);
            await PlaceOn(spot);

            await JumpAndAssertAgainstTheBoundary(
                $"the jump from a perch {highest:F2} m high against the {wall} wall", travelled);
        }
    }

    // The highest places to stand next to the edges: the tallest roof of the row across the road, the roof of the
    // block beside the low shops, the shop's own roof, both end hoardings and both yard walls. Each jumps the ways
    // where no building taller than a jump stands between it and the boundary.
    private static IEnumerable<Perch> Perches()
    {
        yield return new Perch("the office block's roof", new Vector2(27.5f, 30.3f), [East, South, North]);
        yield return new Perch("the apartment block's roof", new Vector2(-6.2f, 30.5f), [West]);
        yield return new Perch("the shop's roof", new Vector2(8f, 2f), [West, East, North, South]);
        yield return new Perch("the west hoarding", new Vector2(-30f, 20f), [West]);
        yield return new Perch("the east hoarding", new Vector2(39f, 20f), [East]);
        yield return new Perch("the left yard wall", new Vector2(-19f, 12f), [North]);
        yield return new Perch("the right yard wall", new Vector2(34f, 12f), [North]);
    }

    private readonly record struct Perch(string Name, Vector2 Spot, Vector2[] Directions);

    // A solid block as high as the given top, standing on the ground with its middle at the spot.
    private async Task AddPerch(Vector2 spot, float top)
    {
        var perch = new StaticBody3D { Name = "Perch", Position = new Vector3(spot.X, 0f, spot.Y) };
        perch.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(PerchSize, top + 1f, PerchSize) },
            Position = new Vector3(0f, (top - 1f) / 2f, 0f),
        });
        _shop.AddChild(perch);
        await BoundedWait.SyncPhysicsFrames(2);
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

    // Stands the player on the highest solid surface under a point on the ground plane.
    private async Task PlaceOn(Vector2 spot)
    {
        var top = new Vector3(spot.X, 60f, spot.Y);
        var query = PhysicsRayQueryParameters3D.Create(top, top with { Y = -3f }, exclude: [_player.GetRid()]);
        var hit = _shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        AssertThat(hit.Count).OverrideFailureMessage($"nothing solid stands under {spot}").IsGreater(0);

        _player.GlobalPosition = new Vector3(spot.X, hit["position"].AsVector3().Y + StandingY + 0.1f, spot.Y);
        _player.Velocity = Vector3.Zero;
        await BoundedWait.SyncPhysicsFrames(6);
    }

    // Jumps from where the player stands towards the boundary, and checks where the player ends.
    private async Task JumpAndAssertAgainstTheBoundary(string what, Vector2 travelled)
    {
        var inside = InsideTheBoundary();
        var start = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        var reach = travelled.X > 0.5f ? inside.End.X - start.X
            : travelled.X < -0.5f ? start.X - inside.Position.X
            : travelled.Y > 0.5f ? inside.End.Y - start.Y
            : start.Y - inside.Position.Y;
        var target = start + travelled * (reach + PastTheBoundary);
        var frames = StepsFor((reach + PastTheBoundary) / PlayerSpeed * 2f + StallSeconds);

        var walk = await PlayerWalker.JumpTo(_player, target, frames, StepsFor(StallSeconds));
        await BoundedWait.SyncPhysicsFrames(StepsFor(LandingSeconds));

        AssertThat(walk.Arrived).OverrideFailureMessage($"{what} got the player through the boundary").IsFalse();
        AssertThat(walk.MinY - StandingY > -GroundSlack)
            .OverrideFailureMessage($"{what} dropped the player to y {walk.MinY - StandingY:F2}, below the ground")
            .IsTrue();
        var stopped = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        AssertThat(inside.HasPoint(stopped))
            .OverrideFailureMessage($"{what} ended at {stopped}, outside the boundary {inside}")
            .IsTrue();
        var wall = AssertStoppedAtAVisibleFace(what, travelled);
        AssertThat(wall.GetPath().ToString().Contains("/Neighbourhood/Boundary/"))
            .OverrideFailureMessage($"{what} ended at {wall.GetPath()}, not at a wall of the boundary")
            .IsTrue();
    }

    // The ground plane inside the four walls of the boundary: their inner faces, as x and z.
    private Rect2 InsideTheBoundary()
    {
        Aabb Wall(string name) =>
            ShownBox((MeshInstance3D)SceneNodes.Require(_shop, $"Neighbourhood/Boundary/{name}/Mesh"));

        var west = Wall("WallWest").End.X;
        var east = Wall("WallEast").Position.X;
        var north = Wall("WallNorth").End.Z;
        var south = Wall("WallSouth").Position.Z;
        return new Rect2(west, north, east - west, south - north);
    }

    // How many physics steps a span of game time takes: a clock that runs faster raises the ticks and the time scale
    // together, so this stays the game's 60 steps a second.
    private static int StepsFor(float seconds) =>
        Mathf.CeilToInt(seconds * Engine.PhysicsTicksPerSecond / (float)Engine.TimeScale);

    // The player stands against a solid body whose own mesh shows it, with its capsule front at that mesh's face.
    private Node AssertStoppedAtAVisibleFace(string where, Vector2 travelled)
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

    private static Aabb ShownBox(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.GetAabb();
}
