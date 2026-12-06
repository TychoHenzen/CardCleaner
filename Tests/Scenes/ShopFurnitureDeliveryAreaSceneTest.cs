using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The shop's furniture delivery area: its ground slots take the furniture boxes in order, and it refuses a box
///     as a full area once there is no room, or when the box would stack into the ceiling.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopFurnitureDeliveryAreaSceneTest
{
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
        _area = _shop.GetNode<DeliveryMarker>("World/Markers/DeliveryPoint");
        _app = _shop.GetNode<StockApp>("PcDesktopViewport/FurnitureApp");
        _ordering = _shop.GetNode<OrderingService>("Services/OrderingService");
        AddNode(_shop);
        _shop.GetNode<MoneyService>("Services/MoneyService").Model.Add(100000);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public async Task ABoxThatWouldStackIntoTheCeilingIsRefusedAsAFullArea()
    {
        var below = BoxOrderItem.OfHeight(2f);
        for (var slot = 0; slot < _area.SlotCount; slot++)
            AssertOnGroundSlot(_ordering.Order(below, _area).Spawned, slot);
        _app.Catalog = new OrderCatalog { Items = [BoxOrderItem.OfHeight(1.5f)] };
        _app.Populate(_app.Catalog);

        // It would rest at 2.02 m with its top at 3.52 m, 2 cm inside the ceiling.
        Presses().PressForRefusal(0, FullText);
        await BoundedWait.ForQueuedFrees();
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
    public async Task AFullFurnitureAreaStacksItsBoxesAndThenSaysItIsFull()
    {
        var delivered = Presses().OrderUntilFull(0);

        AssertThat(delivered.Count).IsGreater(DefaultDeliveryGrid.SlotCount);
        await BoundedWait.ForQueuedFrees();
    }

    private StockPresses Presses() => new(_app, _ordering, _shop.GetNode("World"), OrderBound);

    private void AssertOnGroundSlot(Node3D? delivered, int slot)
    {
        var expected = _area.GlobalPosition + DefaultDeliveryGrid.SlotOffset(slot);
        AssertBool(delivered != null && delivered.GlobalPosition.IsEqualApprox(expected))
            .OverrideFailureMessage($"the box for ground slot {slot} landed at {delivered?.GlobalPosition}")
            .IsTrue();
    }
}
