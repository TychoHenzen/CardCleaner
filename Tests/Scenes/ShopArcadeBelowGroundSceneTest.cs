using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The arcade (the workshop with the cabinet) lies below the ground the street stands on: no floor, wall or ceiling
/// of it rises above the ground, the ground covers it, and the arcade is still well above the depth at which the
/// game treats a body as fallen out of the world, so a player or an item set down there is left where it is.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopArcadeBelowGroundSceneTest
{
    // The top of the ground the street stands on: sidewalk and road surfaces are at 0, the grass under everything is
    // just below them.
    private const float StreetGroundY = 0f;

    private Node3D _shop = null!;
    private Node3D _workshop = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopSceneServices.Instantiate();
        AddNode(_shop);
        await ShopPauseRig.SettleAsync();
        _workshop = SceneNodes.Require(_shop, "World/Workshop");
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void TheArcadeLiesWhollyBelowTheGroundThatCoversIt()
    {
        var extent = Extent();

        AssertThat(extent.Top < StreetGroundY)
            .OverrideFailureMessage($"the arcade reaches up to y {extent.Top:F2}, above the ground at {StreetGroundY}")
            .IsTrue();
        AssertThat(extent.Bottom < extent.Top).OverrideFailureMessage("the arcade has no height").IsTrue();
        AssertGroundCoversTheArcade(extent);
        AssertTheArcadeIsNotOutOfTheWorld(extent.Bottom);
    }

    [TestCase]
    public async Task AnItemSetDownInTheArcadeStaysWhereItWasPut()
    {
        var floorY = _workshop.GlobalPosition.Y;
        var spot = new Vector3(_workshop.GlobalPosition.X - 3.8f, floorY + 0.5f, _workshop.GlobalPosition.Z + 3.6f);
        var item = new RigidBody3D { Freeze = false, GravityScale = 0f };
        item.AddToGroup("Cards");
        _shop.AddChild(item);
        item.GlobalPosition = spot;
        var fallen = _shop.GetNode<FallenItemReturn>("FallenItems");

        fallen.ReturnFallen();
        await ISceneRunner.SyncPhysicsFrame;

        AssertThat(item.GlobalPosition.DistanceTo(spot) < 0.01f)
            .OverrideFailureMessage($"the item put at {spot} was moved to {item.GlobalPosition}")
            .IsTrue();

        item.QueueFree();
        await BoundedWait.ForQueuedFrees();
    }

    // Neither the floor, the entry nor the cabinet is where the game counts a body as fallen out of the world, and the
    // floor is well above that depth.
    private void AssertTheArcadeIsNotOutOfTheWorld(float bottom)
    {
        var entry = SceneNodes.Require(_workshop, "WorkshopEntry").GlobalPosition;
        var cabinet = SceneNodes.Require(_workshop, "Cabinet").GlobalPosition;

        AssertThat(WorldLimits.HasFallen(bottom)).OverrideFailureMessage($"the arcade floor at y {bottom:F2}")
            .IsFalse();
        AssertThat(WorldLimits.HasFallen(entry.Y)).OverrideFailureMessage($"the arcade's entry at y {entry.Y:F2}")
            .IsFalse();
        AssertThat(WorldLimits.HasFallen(cabinet.Y)).IsFalse();
        // ASSUMPTION: 10 m of margin above the fall limit is deep enough to stay clear of it and shallow enough to see.
        AssertThat(bottom > WorldLimits.FallLimitY + 10f).IsTrue();
    }

    // The grass is over the whole arcade, below the street's surfaces and above the arcade's ceiling.
    private void AssertGroundCoversTheArcade(VerticalExtent extent)
    {
        var mesh = (MeshInstance3D)SceneNodes.Require(_shop, "Neighbourhood/Ground");
        var box = mesh.GlobalTransform * mesh.GetAabb();
        var footprint = new Rect2(_workshop.GlobalPosition.X - 20f, _workshop.GlobalPosition.Z - 20f, 40f, 40f);

        AssertThat(box.Position.X <= footprint.Position.X && box.End.X >= footprint.End.X
                   && box.Position.Z <= footprint.Position.Y && box.End.Z >= footprint.End.Y)
            .OverrideFailureMessage($"the ground {box} does not reach over the arcade at {footprint}")
            .IsTrue();
        AssertThat(box.End.Y <= StreetGroundY && box.End.Y > extent.Top)
            .OverrideFailureMessage($"the ground's top {box.End.Y:F2} is not between the arcade and the street")
            .IsTrue();
    }

    // The lowest and highest point of everything the arcade is made of: its meshes, its wall cells and its shapes.
    private VerticalExtent Extent()
    {
        var heights = SceneNodes.Descendants(_workshop).SelectMany(HeightsOf).ToList();

        AssertThat(heights.Count).OverrideFailureMessage("the arcade has no geometry to measure").IsGreater(0);
        return new VerticalExtent(heights.Min(), heights.Max());
    }

    private static IEnumerable<float> HeightsOf(Node node)
    {
        switch (node)
        {
            case GeometryInstance3D geometry when geometry.IsVisibleInTree():
                var box = geometry.GlobalTransform * geometry.GetAabb();
                return [box.Position.Y, box.End.Y];
            case CollisionShape3D { Shape: BoxShape3D boxShape } shape:
                var half = boxShape.Size.Y / 2f;
                return [shape.GlobalPosition.Y - half, shape.GlobalPosition.Y + half];
            case GridMap grid:
                return grid.GetUsedCells().SelectMany(cell =>
                {
                    var centre = grid.ToGlobal(grid.MapToLocal(cell)).Y;
                    return new[] { centre - grid.CellSize.Y / 2f, centre + grid.CellSize.Y / 2f };
                });
            default:
                return [];
        }
    }

    private readonly record struct VerticalExtent(float Bottom, float Top);
}
