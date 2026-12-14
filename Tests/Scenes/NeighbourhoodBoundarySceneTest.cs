using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using static CardCleaner.Tests.Scenes.NeighbourhoodSolids;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// One closed boundary stands around everything the player can reach outside, and solid ground lies under all of it.
/// A player who jumps over a yard wall, a hoarding or a low shop front lands on that ground, and the boundary is too
/// tall for any jump from the highest place to stand inside it. Each wall of it is a visible mesh with a shape the size
/// of that mesh, so nothing invisible stops the player. `StreetWalkSceneTest` jumps the real player at every edge.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NeighbourhoodBoundarySceneTest
{
    private static readonly string[] WallNames = ["WallNorth", "WallEast", "WallSouth", "WallWest"];
    private const float GrassTopY = -0.05f;
    private const float RayTopY = 60f;
    private const float GridStep = 2f;

    // ASSUMPTION: half a metre above the apex covers the capsule's rounded bottom and a jump started a step early.
    private const float JumpMargin = 0.5f;

    // ASSUMPTION: 2 m of earth between the grass collision and the arcade's ceiling keeps the two apart.
    private const float ArcadeClearance = 2f;

    private Node3D _shop = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopSceneServices.Instantiate();
        AddNode(_shop);
        await ShopPauseRig.SettleAsync();
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void TheBoundaryIsAClosedRingOfWallsThatEachShowWhatStopsThePlayer()
    {
        var walls = WallNames.Select(Wall).ToList();
        foreach (var wall in walls)
        {
            var shape = BoxOf(wall.Shape);
            var mesh = wall.Mesh.GlobalTransform * wall.Mesh.GetAabb();
            AssertThat(wall.Mesh.IsVisibleInTree()).OverrideFailureMessage($"{wall.Name} is not visible").IsTrue();
            AssertThat(wall.Shape.Disabled).OverrideFailureMessage($"{wall.Name} has its shape turned off").IsFalse();
            AssertThat(Matches(shape, mesh))
                .OverrideFailureMessage($"{wall.Name} stops the player at {shape} but shows {mesh}")
                .IsTrue();
        }

        // Each wall meets the next one round the ring (north, east, south, west, north), so no gap is left in it.
        for (var i = 0; i < walls.Count; i++)
        {
            var here = BoxOf(walls[i].Shape);
            var next = BoxOf(walls[(i + 1) % walls.Count].Shape);
            AssertThat(here.Intersects(next))
                .OverrideFailureMessage($"{walls[i].Name} does not meet {walls[(i + 1) % walls.Count].Name}")
                .IsTrue();
        }
    }

    [TestCase]
    public void EverythingThePlayerCanReachOutsideLiesInsideTheBoundary()
    {
        var inside = Inside();
        foreach (var (shape, box) in SolidsInside(_shop))
        {
            var footprint = new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z);
            AssertThat(inside.Encloses(footprint))
                .OverrideFailureMessage($"{shape.GetPath()} at {footprint} lies outside the boundary {inside}")
                .IsTrue();
        }
    }

    [TestCase]
    public void SolidGroundLiesUnderEverythingInsideTheBoundaryAndClearOfTheArcade()
    {
        var inside = Inside();
        var missing = new List<Vector2>();
        for (var x = inside.Position.X + GridStep / 2f; x < inside.End.X; x += GridStep)
        {
            for (var z = inside.Position.Y + GridStep / 2f; z < inside.End.Y; z += GridStep)
            {
                var top = SurfaceAt(new Vector2(x, z));
                if (top == null || top < GrassTopY - 0.01f)
                    missing.Add(new Vector2(x, z));
            }
        }

        AssertThat(missing.Count)
            .OverrideFailureMessage($"no ground under {missing.Count} points inside the boundary, such as " +
                                    $"{string.Join(", ", missing.Take(5))}")
            .IsEqual(0);

        // The grass over the arcade is solid and stays clear of the arcade's ceiling below it.
        var ceiling = _shop.GetNode<CollisionShape3D>("World/Workshop/WorkshopGrid/Ceiling/CollisionShape3D");
        var slab = BoxOf(_shop.GetNode<CollisionShape3D>("Neighbourhood/GroundBody/Shape"));
        AssertThat(slab.Position.Y - BoxOf(ceiling).End.Y >= ArcadeClearance)
            .OverrideFailureMessage($"the ground's collision reaches down to y {slab.Position.Y:F2}, near the " +
                                    $"arcade's ceiling top at {BoxOf(ceiling).End.Y:F2}")
            .IsTrue();
    }

    [TestCase]
    public void TheBoundaryStandsAboveAnyJumpFromTheHighestPlaceToStandInsideIt()
    {
        var highest = HighestTop(_shop);
        var apex = JumpApex(_shop);
        var wallTop = WallNames.Select(name => BoxOf(Wall(name).Shape).End.Y).Min();

        AssertThat(wallTop >= highest + apex + JumpMargin)
            .OverrideFailureMessage($"the boundary tops out at y {wallTop:F2}, a jump from the highest surface " +
                                    $"({highest:F2}) rises {apex:F2} above it, plus {JumpMargin} m of margin")
            .IsTrue();
    }

    // The ground plane inside the walls: their inner faces, as x and z.
    private Rect2 Inside()
    {
        var west = BoxOf(Wall("WallWest").Shape).End.X;
        var east = BoxOf(Wall("WallEast").Shape).Position.X;
        var north = BoxOf(Wall("WallNorth").Shape).End.Z;
        var south = BoxOf(Wall("WallSouth").Shape).Position.Z;
        return new Rect2(west, north, east - west, south - north);
    }

    // The top of the first solid thing under a point on the ground plane, or null when nothing is there.
    private float? SurfaceAt(Vector2 point)
    {
        var above = new Vector3(point.X, RayTopY, point.Y);
        var query = PhysicsRayQueryParameters3D.Create(above, above with { Y = -3f });
        var hit = _shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : hit["position"].AsVector3().Y;
    }

    private WallParts Wall(string name)
    {
        var wall = SceneNodes.Require(_shop, $"Neighbourhood/Boundary/{name}");
        return new WallParts(name, wall.GetNode<CollisionShape3D>("Shape"), wall.GetNode<MeshInstance3D>("Mesh"));
    }

    private readonly record struct WallParts(string Name, CollisionShape3D Shape, MeshInstance3D Mesh);

    private static bool Matches(Aabb shape, Aabb mesh)
    {
        const float Tolerance = 0.01f;
        return shape.Position.DistanceTo(mesh.Position) < Tolerance && shape.End.DistanceTo(mesh.End) < Tolerance;
    }
}
