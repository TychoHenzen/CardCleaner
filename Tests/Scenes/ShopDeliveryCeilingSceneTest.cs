using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     No delivery area of the shop scene, the workshop's included, accepts a stack that rises into what is over it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopDeliveryCeilingSceneTest
{
    private const float ShopCeilingUnderside = 3.5f;
    private const float AboveTheFloor = 0.05f;
    private const float RayReach = 50f;
    private const float CellInset = 0.01f;
    private const float Tolerance = 0.0001f;

    private Node3D _shop = null!;

    [BeforeTest]
    public async Task Setup()
    {
        // The rig registers no save slot, so the scene neither loads nor writes one.
        _shop = ShopOrderingRig.LoadShopWithServices();
        ShopScenePlayer.Sideline(_shop);
        AddNode(_shop);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void NoDeliveryAreaStacksPastTheCeilingAboveIt()
    {
        var furniture = _shop.GetNode<DeliveryMarker>("World/Markers/DeliveryPoint");
        var areas = SceneNodes.Descendants(_shop).OfType<DeliveryMarker>().ToList();
        // A search or rays that found nothing would let the check below pass on nothing.
        AssertBool(areas.Contains(furniture)).IsTrue();
        AssertFloat(LowestOverhead(furniture) ?? 0f).IsEqualApprox(ShopCeilingUnderside, Tolerance);

        var reaching = areas
            .Select(area => (Area: area, Top: area.GlobalPosition.Y + area.MaxStackHeight, Over: LowestOverhead(area)))
            .Where(found => found.Over is { } underside && found.Top > underside + Tolerance)
            .Select(found => $"{_shop.GetPathTo(found.Area)} stacks to {found.Top} under {found.Over}");

        AssertThat(string.Join(", ", reaching)).IsEmpty();
    }

    // The lowest thing overhead anywhere over the area's ground cells, as a world height, or null when nothing is.
    private static float? LowestOverhead(DeliveryMarker area) =>
        Enumerable.Range(0, area.SlotCount)
            .SelectMany(slot => CellSamples(area, slot))
            .Select(from => UndersideAbove(area.GetWorld3D(), from))
            .Min();

    // The centre and the four corners of one ground cell, just above the area's floor.
    private static IEnumerable<Vector3> CellSamples(DeliveryMarker area, int slot)
    {
        var centre = area.GlobalPosition + area.SlotOffset(slot) + Vector3.Up * AboveTheFloor;
        var half = area.CellSize / 2f - Vector2.One * CellInset;
        return new[] { Vector2.Zero, half, -half, new Vector2(half.X, -half.Y), new Vector2(-half.X, half.Y) }
            .Select(corner => centre + new Vector3(corner.X, 0f, corner.Y));
    }

    private static float? UndersideAbove(World3D world, Vector3 from)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * RayReach);
        var hit = world.DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }
}
