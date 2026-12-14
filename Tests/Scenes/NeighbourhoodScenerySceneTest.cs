using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The neighbourhood is solid: every building, house and street object is a body with a shape the size of what it
/// shows. The scenery keeps out of the shop's footprint, so the walk and marker tests keep their results, and props
/// keep a clear gap in x from the customer markers.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NeighbourhoodScenerySceneTest
{
    private const float PropClearanceX = 1f;
    private static readonly string[] CustomerMarkerNames = ["CustomerSpawn", "CustomerDespawn"];

    // The neighbourhood nodes that are not scenery: the ground under everything, and the pieces that close the
    // street in, which meet the shop's own walls and sidewalk by design. The boundary ring stands far outside them all.
    private static readonly string[] BoundaryNodeNames = ["Ground", "Walkways", "Fences", "Boundary"];

    private Node3D _shop = null!;
    private Node3D _neighbourhood = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopSceneServices.Instantiate();
        AddNode(_shop);
        await ShopPauseRig.SettleAsync();
        _neighbourhood = SceneNodes.Require(_shop, "Neighbourhood");
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void EveryBuildingAndStreetObjectIsSolidAndAsBigAsItShows()
    {
        foreach (var name in new[] { "Facades", "Props" })
        {
            foreach (var child in SceneNodes.Require(_neighbourhood, name).GetChildren())
                AssertSolid((Node3D)child);
        }

        AssertSolid(SceneNodes.Require(_neighbourhood, "NeighbourLeft"));
        AssertSolid(SceneNodes.Require(_neighbourhood, "NeighbourRight"));

        foreach (var slot in SolidSlots())
            AssertShapeMatchesWhatIsShown(slot);
    }

    [TestCase]
    public void SceneryAndTheWallsAroundTheStreetKeepOutOfTheShop()
    {
        foreach (var visual in SceneNodes.VisibleVisuals(_neighbourhood).Where(v => !IsBoundary(v)))
        {
            var footprint = SceneNodes.Footprint(visual);
            AssertThat(footprint.Intersects(NeighbourhoodBounds.ShopAndStreet))
                .OverrideFailureMessage($"{visual.GetPath()} at {footprint} intrudes the shop and street footprint")
                .IsFalse();
        }

        foreach (var name in BoundaryNodeNames.Where(n => n != "Ground"))
        {
            foreach (var visual in SceneNodes.VisibleVisuals(SceneNodes.Require(_neighbourhood, name)))
            {
                var footprint = SceneNodes.Footprint(visual);
                AssertThat(footprint.Intersects(NeighbourhoodBounds.ShopBuilding))
                    .OverrideFailureMessage($"{visual.GetPath()} at {footprint} intrudes the shop building")
                    .IsFalse();
            }
        }
    }

    [TestCase]
    public void PropsKeepClearOfCustomerMarkers()
    {
        var propVisuals = SceneNodes.VisibleVisuals(SceneNodes.Require(_neighbourhood, "Props")).ToList();

        foreach (var markerName in CustomerMarkerNames)
        {
            var marker = SceneNodes.Require(_shop, $"World/Markers/{markerName}");
            var markerX = marker.GlobalPosition.X;
            foreach (var visual in propVisuals)
            {
                var footprint = SceneNodes.Footprint(visual);
                var gap = markerX < footprint.Position.X
                    ? footprint.Position.X - markerX
                    : markerX > footprint.End.X ? markerX - footprint.End.X : 0f;
                AssertThat(gap >= PropClearanceX)
                    .OverrideFailureMessage(
                        $"{visual.GetPath()} is {gap} m from {marker.GetPath()} in x, under {PropClearanceX} m")
                    .IsTrue();
            }
        }
    }

    private static bool IsBoundary(Node node) =>
        BoundaryNodeNames.Any(name => node.GetPath().ToString().Contains($"/Neighbourhood/{name}"));

    // Every art slot under the buildings, houses and props: the nodes that carry a Body.
    private System.Collections.Generic.List<ShopArtSlot> SolidSlots() =>
        SceneNodes.Descendants(_neighbourhood)
            .OfType<ShopArtSlot>()
            .Where(slot => slot.GetNodeOrNull<StaticBody3D>("Body") != null)
            .ToList();

    // The box around what the object shows and the box of its shapes agree to within a hand.
    private static void AssertShapeMatchesWhatIsShown(ShopArtSlot slot)
    {
        // ASSUMPTION: a shape within a quarter of a metre of what the object shows is where the player sees it.
        const float Tolerance = 0.25f;
        var shown = Shown(slot);
        var solid = SolidBox(slot);
        foreach (var (label, shownEdge, solidEdge) in new[]
                 {
                     ("min x", shown.Position.X, solid.Position.X), ("max x", shown.End.X, solid.End.X),
                     ("min z", shown.Position.Z, solid.Position.Z), ("max z", shown.End.Z, solid.End.Z),
                 })
        {
            AssertThat(Mathf.Abs(shownEdge - solidEdge) <= Tolerance)
                .OverrideFailureMessage($"{slot.GetPath()} shows {label} {shownEdge:F2} but is solid to {solidEdge:F2}")
                .IsTrue();
        }
    }

    private static void AssertSolid(Node3D slot)
    {
        var body = slot.GetNodeOrNull<StaticBody3D>("Body");
        AssertThat(body).OverrideFailureMessage($"{slot.GetPath()} has no Body, so the player walks through it")
            .IsNotNull();
        var shapes = body!.GetChildren().OfType<CollisionShape3D>().Where(s => s.Shape != null && !s.Disabled);
        AssertThat(shapes.Count()).OverrideFailureMessage($"{body.GetPath()} holds no collision shape")
            .IsGreaterEqual(1);
    }

    // The box around everything an art slot shows: its loaded art, or its placeholder while the art is missing.
    private static Aabb Shown(ShopArtSlot slot)
    {
        var visuals = SceneNodes.VisibleVisuals(slot).OfType<GeometryInstance3D>().ToList();
        AssertThat(visuals.Count).OverrideFailureMessage($"{slot.GetPath()} shows nothing").IsGreaterEqual(1);
        return Union(visuals.Select(v => v.GlobalTransform * v.GetAabb()));
    }

    // The box around the shapes of an art slot's body, in global space.
    private static Aabb SolidBox(ShopArtSlot slot)
    {
        var body = slot.GetNode<StaticBody3D>("Body");
        var boxes = body.GetChildren().OfType<CollisionShape3D>()
            .Select(shape => shape.GlobalTransform * ShapeBox(shape.Shape));
        return Union(boxes);
    }

    // The local box of a shape: the street bodies are boxes, anything else is measured by its debug mesh.
    private static Aabb ShapeBox(Shape3D shape) =>
        shape is BoxShape3D box ? new Aabb(-box.Size / 2f, box.Size) : shape.GetDebugMesh().GetAabb();

    private static Aabb Union(System.Collections.Generic.IEnumerable<Aabb> boxes) =>
        boxes.Aggregate((total, next) => total.Merge(next));
}
