using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The delivery areas of the shop scene and the ceilings over them: no area accepts a stack that rises into what
///     is above it, and the furniture area still takes the furniture boxes on its ground slots in order and refuses
///     one once it is full.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopDeliveryCeilingSceneTest
{
    private const float ShopCeilingUnderside = 3.5f;
    private const float LowStackTop = 2f;
    private const float TallBoxHeight = 1.5f;
    private const float AboveTheFloor = 0.05f;
    private const float RayReach = 50f;
    private const float CellInset = 0.01f;
    private const float Tolerance = 0.0001f;
    private const int TopUp = 100000;
    private const int OrderBound = 100;
    private const string FullText = "The delivery area is full";

    private Node3D _shop = null!;
    private DeliveryMarker _area = null!;
    private StockApp _app = null!;
    private OrderingService _ordering = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopOrderingRig.LoadShopWithServices();
        ShopScenePlayer.Sideline(_shop);
        _area = _shop.GetNode<DeliveryMarker>("World/Markers/DeliveryPoint");
        _app = _shop.GetNode<StockApp>("PcDesktopViewport/FurnitureApp");
        _ordering = _shop.GetNode<OrderingService>("Services/OrderingService");
        AddNode(_shop);
        _shop.GetNode<MoneyService>("Services/MoneyService").Model.Add(TopUp);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void NoDeliveryAreaStacksPastTheCeilingAboveIt()
    {
        // Rays that missed every ceiling would let the check below pass on nothing.
        AssertFloat(LowestOverhead(_area) ?? 0f).IsEqualApprox(ShopCeilingUnderside, Tolerance);

        var areas = SceneNodes.Descendants(_shop).OfType<DeliveryMarker>().ToList();
        var reaching = areas
            .Select(area => (Area: area, Top: area.GlobalPosition.Y + area.MaxStackHeight, Over: LowestOverhead(area)))
            .Where(found => found.Over is { } underside && found.Top > underside + Tolerance)
            .Select(found => $"{_shop.GetPathTo(found.Area)} stacks to {found.Top} under {found.Over}");

        AssertThat(areas.Contains(_area)).IsTrue();
        AssertThat(string.Join(", ", reaching)).IsEmpty();
    }

    [TestCase]
    public void ABoxThatWouldStackIntoTheCeilingIsRefusedAsAFullArea()
    {
        var below = BoxItem(LowStackTop);
        for (var slot = 0; slot < _area.SlotCount; slot++)
            AssertOnGroundSlot(_ordering.Order(below, _area).Spawned, slot);
        _app.Catalog = new OrderCatalog { Items = [BoxItem(TallBoxHeight)] };
        _app.Populate(_app.Catalog);

        // It would rest at 2.02 m with its top at 3.52 m, 2 cm inside the ceiling.
        Presses().PressForRefusal(0, FullText);
    }

    [TestCase]
    public void EveryFurnitureBoxTakesAGroundSlotOfTheEmptyAreaInOrder()
    {
        // The packing station unlocks above a new shop's level, and this is about room, not unlocks.
        _ordering.Progression = new OpenProgression();
        var items = _app.Catalog!.Items;
        AssertThat(items.Length).IsBetween(1, DefaultDeliveryGrid.SlotCount);

        for (var slot = 0; slot < DefaultDeliveryGrid.SlotCount; slot++)
            AssertOnGroundSlot(_ordering.Order(items[slot % items.Length]).Spawned, slot);
    }

    [TestCase]
    public void AFullFurnitureAreaStacksItsBoxesAndThenSaysItIsFull()
    {
        var delivered = Presses().OrderUntilFull(0);

        AssertThat(delivered.Count).IsGreater(DefaultDeliveryGrid.SlotCount);
    }

    private StockPresses Presses() => new(_app, _ordering, _shop.GetNode("World"), OrderBound);

    private void AssertOnGroundSlot(Node3D? delivered, int slot)
    {
        var expected = _area.GlobalPosition + DefaultDeliveryGrid.SlotOffset(slot);
        AssertBool(delivered != null && delivered.GlobalPosition.IsEqualApprox(expected))
            .OverrideFailureMessage($"the box for ground slot {slot} landed at {delivered?.GlobalPosition}")
            .IsTrue();
    }

    // The lowest thing overhead anywhere over the area's ground cells, as a world height, or null when nothing is.
    private float? LowestOverhead(DeliveryMarker area) =>
        Enumerable.Range(0, area.SlotCount).SelectMany(slot => CellSamples(area, slot)).Select(UndersideAbove).Min();

    // The centre and the four corners of one ground cell, just above the area's floor.
    private static IEnumerable<Vector3> CellSamples(DeliveryMarker area, int slot)
    {
        var centre = area.GlobalPosition + area.SlotOffset(slot) + Vector3.Up * AboveTheFloor;
        var half = area.CellSize / 2f - Vector2.One * CellInset;
        return new[] { Vector2.Zero, half, -half, new Vector2(half.X, -half.Y), new Vector2(-half.X, half.Y) }
            .Select(corner => centre + new Vector3(corner.X, 0f, corner.Y));
    }

    private float? UndersideAbove(Vector3 from)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * RayReach);
        var hit = _shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }

    // A box with a furniture box's floor space and the given height, sold under an id a new shop has unlocked.
    private static OrderItem BoxItem(float height)
    {
        var root = new Node3D { Name = "Box" };
        var collider = new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(1f, height, 0.8f) },
            Position = new Vector3(0f, height / 2f, 0f)
        };
        root.AddChild(collider);
        collider.Owner = root;
        var scene = new PackedScene();
        scene.Pack(root);
        root.Free();
        return new OrderItem { Id = "shelf_unit", DisplayName = "Tall box", Price = 1, Scene = scene };
    }
}
