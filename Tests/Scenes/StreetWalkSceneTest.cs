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
    private const float SidewalkZ = 14f;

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
    private StreetRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        _player = _shop.GetNode<CharacterBody3D>("Player");
        _rig = new StreetRig(_shop, _player);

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
            var shown = StreetRig.ShownBox(slot);
            var front = FrontAtBodyHeight(slot);
            var x = slot.GlobalPosition.X;
            await _rig.PlaceAt(new Vector2(x, SidewalkZ));

            var walk = await _rig.WalkTo(new Vector2(x, shown.End.Z + 1.5f));

            AssertThat(walk.Arrived).OverrideFailureMessage($"the player walked through {name}").IsFalse();
            // The capsule's front touches the front of what the player sees at its own height.
            var gap = front - (_player.GlobalPosition.Z + _rig.Radius);
            AssertThat(gap is >= -StreetRig.StopTolerance and <= StreetRig.StopTolerance)
                .OverrideFailureMessage($"the player stopped {gap:F2} m from the front of {name}")
                .IsTrue();
        }
    }

    [TestCase]
    public async Task ThePlayerCrossesTheRoadAndStopsAgainstTheFrontOfABuilding()
    {
        using var clock = FastClock.Start();
        await _rig.PlaceAt(new Vector2(18.05f, 10f));

        // Out of the road door, over the sidewalk, across the road, up onto the far sidewalk.
        Vector2[] route = [new(18.05f, 14.5f), new(20.5f, 14.5f), new(20.5f, 26f)];
        foreach (var waypoint in route)
        {
            var walk = await _rig.WalkTo(waypoint);
            AssertThat(walk.Arrived).OverrideFailureMessage($"the player did not reach {waypoint}").IsTrue();
            AssertThat(_player.GlobalPosition.Y > WorldLimits.FallLimitY).IsTrue();
        }

        // The far sidewalk is the kerb's height above the road.
        AssertThat(_player.GlobalPosition.Y > StreetRig.StandingY + 0.1f)
            .OverrideFailureMessage($"the player stands at {_player.GlobalPosition.Y:F2}, not on the far sidewalk")
            .IsTrue();

        var toTheShops = await _rig.WalkTo(new Vector2(20.5f, 31f));

        AssertThat(toTheShops.Arrived).OverrideFailureMessage("the player walked into the building").IsFalse();
        var front = BuildingFrontAt(20.5f);
        AssertThat(Mathf.Abs(front - (_player.GlobalPosition.Z + _rig.Radius)) <= StreetRig.StopTolerance)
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
            await _rig.PlaceAt(edge.From);

            var walk = await _rig.WalkTo(edge.To);

            AssertThat(walk.Arrived).OverrideFailureMessage($"nothing stops the player at {edge.Name}").IsFalse();
            var stopped = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
            _rig.AssertStoppedAtAVisibleFace(edge.Name, (edge.To - edge.From).Normalized());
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
            await _rig.PlaceAt(edge.From);

            await _rig.JumpAndAssertAgainstTheBoundary(
                $"the jump towards {edge.Name}", (edge.To - edge.From).Normalized());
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
                await _rig.PlaceOn(perch.Spot);

                await _rig.JumpAndAssertAgainstTheBoundary(
                    $"the jump from {perch.Name} towards {direction}", direction);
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
        var inside = _rig.InsideTheBoundary();
        var middle = inside.GetCenter();
        (string Wall, Vector2 Spot, Vector2 Travelled)[] cases =
        [
            ("north", new Vector2(middle.X, inside.Position.Y + StreetRig.PerchSize / 2f), North),
            ("south", new Vector2(middle.X, inside.End.Y - StreetRig.PerchSize / 2f), South),
            ("west", new Vector2(inside.Position.X + StreetRig.PerchSize / 2f, middle.Y), West),
            ("east", new Vector2(inside.End.X - StreetRig.PerchSize / 2f, middle.Y), East),
        ];

        foreach (var (wall, spot, travelled) in cases)
        {
            await _rig.AddPerch(spot, highest);
            await _rig.PlaceOn(spot);

            await _rig.JumpAndAssertAgainstTheBoundary(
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
            .Select(StreetRig.ShownBox)
            .Single(box => box.Position.X < x && box.End.X > x)
            .Position.Z;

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
}
