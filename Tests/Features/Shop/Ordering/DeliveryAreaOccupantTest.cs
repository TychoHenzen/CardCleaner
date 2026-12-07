using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Ordering;

/// <summary>
///     A delivery area counts what it did not deliver: an order or a packed furniture box never lands inside a body
///     standing on its cells, whoever put it there, while the room's static bodies take no cell.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class DeliveryAreaOccupantTest
{
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private const string FurnitureCatalogPath = "res://Data/Shop/Furniture/FurnitureItems.tres";
    private const string BoxCatalogPath = "res://Data/Shop/FurnitureOrderCatalog.tres";
    private const int SettleFrames = 2;
    private const int Balance = 1000;
    private const uint PlayerLayer = 1;
    private const float StockCell = 0.9f;
    private static readonly Vector3 StockAt = new(40f, 0f, 40f);
    private static readonly Vector3 FurnitureAt = new(80f, 0f, 40f);
    private static readonly Vector3 SingleAt = new(60f, 0f, 40f);
    private static readonly Vector3 OffTheArea = new(40f, 0f, 50f);
    private static readonly Vector3 CharacterSize = new(0.6f, 1.8f, 0.6f);

    private Node3D _world = null!;
    private DeliveryMarker _stock = null!;
    private IMoneyAccount _money = null!;
    private OrderingService _ordering = null!;
    private OrderItem _box = null!;

    [BeforeTest]
    public void Setup()
    {
        _world = AddNode(new Node3D());
        // One floor under both areas, its top at y 0. Like the shop's stock area: 4 x 3 cells of 0.9 m.
        _world.AddChild(Slab(new Vector3(60f, -0.1f, 40f), new Vector3(80f, 0.2f, 40f)));
        _stock = new DeliveryMarker
        {
            Position = StockAt, Columns = 4, Rows = 3, CellSize = new Vector2(StockCell, StockCell),
            MaxStackHeight = 1.5f,
        };
        _world.AddChild(_stock);
        _money = new MoneyAccount(Balance);
        _ordering = new OrderingService
            { DeliveryPoint = _stock, SpawnRoot = _world, Money = _money, Progression = new OpenProgression() };
        _world.AddChild(_ordering);
        _box = new OrderItem
            { Id = "cardboard_box", DisplayName = "Box", Price = 10, Scene = GD.Load<PackedScene>(BoxScene) };
    }

    [TestCase]
    public async Task AnOrderNeverLandsInsideABoxSetDownOnTheArea()
    {
        var setDown = SetDownBox(Cell(_stock, 0));
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        var delivered = Delivered(_ordering.Order(_box));

        AssertAt(delivered, Cell(_stock, 1));
        AssertNoOverlap(delivered, setDown);
    }

    [TestCase]
    public async Task AnItemTakenOffTheAreaAndPutBackStillCounts()
    {
        var first = Delivered(_ordering.Order(_box));
        first.GlobalPosition = OffTheArea;
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();
        // While the first box stands elsewhere, the area forgets it and gives its cell to the next order.
        var second = Delivered(_ordering.Order(_box));
        AssertAt(second, Cell(_stock, 0));

        first.GlobalPosition = Cell(_stock, 1);
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();
        var third = Delivered(_ordering.Order(_box));

        AssertAt(third, Cell(_stock, 2));
        AssertNoOverlap(third, first);
        AssertNoOverlap(third, second);
    }

    [TestCase]
    public async Task TheRoomsStaticBodiesTakeNoCell()
    {
        // A ceiling slab inside the stack height, over the floor the setup already put under the area.
        _world.AddChild(Slab(StockAt + new Vector3(0f, 1.3f, 0f), new Vector3(10f, 0.2f, 10f)));
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        AssertAt(Delivered(_ordering.Order(_box)), Cell(_stock, 0));
    }

    [TestCase]
    public async Task APlayerStandingOnACellKeepsOrdersOffIt()
    {
        AddCharacter(Cell(_stock, 0), PlayerLayer);
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        AssertAt(Delivered(_ordering.Order(_box)), Cell(_stock, 1));
    }

    // Customers and the restocker are on no collision layer, so an item delivered where one stands pushes nobody.
    [TestCase]
    public async Task ACharacterOnNoCollisionLayerTakesNoCell()
    {
        AddCharacter(Cell(_stock, 0), 0);
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        AssertAt(Delivered(_ordering.Order(_box)), Cell(_stock, 0));
    }

    [TestCase]
    public async Task AnOrderNeverLandsInsideAShelfPlacedOnTheArea()
    {
        var furniture = AddFurnitureArea();
        var item = GD.Load<FurnitureCatalog>(FurnitureCatalogPath).Find("shelf_unit")!;
        var cell = Cell(furniture, 0);
        var shelf = PlacedFurniture.Create(item, new FurniturePose(cell.X, cell.Z, 0))!;
        shelf.StandUnder(_world);
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        var delivered = Delivered(_ordering.Order(_box, furniture));

        AssertOnALaterCell(delivered, furniture);
        AssertNoOverlap(delivered, shelf.GetNode<Node3D>(PlacedFurniture.ContentName));
    }

    [TestCase]
    public async Task APackedFurnitureBoxNeverLandsInsideABoxSetDownOnTheArea()
    {
        var furniture = AddFurnitureArea();
        var setDown = SetDownBox(Cell(furniture, 0));
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        var spawn = new FurnitureBoxSpawn(GD.Load<OrderCatalog>(BoxCatalogPath), _world, furniture);
        var packed = spawn.OnDeliveryArea("shelf_unit", Vector2.Zero)!;

        AssertOnALaterCell(packed, furniture);
        AssertNoOverlap(packed, setDown);
    }

    // One cell, too low for a second cardboard box on top of the first.
    [TestCase]
    public async Task AnAreaFullOfSetDownBoxesRefusesUntilOneIsTakenAway()
    {
        var single = new DeliveryMarker
        {
            Position = SingleAt, Columns = 1, Rows = 1, CellSize = new Vector2(StockCell, StockCell),
            MaxStackHeight = 1f,
        };
        _world.AddChild(single);
        var setDown = SetDownBox(Cell(single, 0));
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();

        var refused = _ordering.Order(_box, single);

        AssertThat(refused.Status).IsEqual(OrderStatus.DeliveryFull);
        AssertThat(_money.Balance).IsEqual(Balance);
        setDown.GlobalPosition = OffTheArea;
        AssertThat(await BoundedWait.PhysicsFrames(SettleFrames)).IsNull();
        AssertAt(Delivered(_ordering.Order(_box, single)), Cell(single, 0));
    }

    // Like the shop's furniture delivery area: the default 3 x 2 grid of 2.3 x 1.5 m cells.
    private DeliveryMarker AddFurnitureArea()
    {
        var marker = new DeliveryMarker { Position = FurnitureAt };
        _world.AddChild(marker);
        return marker;
    }

    // A cardboard box put on the floor by anything but the area itself, as the player's hand sets one down.
    private Node3D SetDownBox(Vector3 at)
    {
        var box = GD.Load<PackedScene>(BoxScene).Instantiate<Node3D>();
        _world.AddChild(box);
        box.GlobalPosition = at;
        return box;
    }

    private void AddCharacter(Vector3 feet, uint layer)
    {
        var character = new CharacterBody3D { CollisionLayer = layer, CollisionMask = 0 };
        character.AddChild(new CollisionShape3D
            { Shape = new BoxShape3D { Size = CharacterSize }, Position = Vector3.Up * (CharacterSize.Y / 2f) });
        _world.AddChild(character);
        character.GlobalPosition = feet;
    }

    private static StaticBody3D Slab(Vector3 centre, Vector3 size)
    {
        var slab = new StaticBody3D { Position = centre };
        slab.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return slab;
    }

    private static Vector3 Cell(DeliveryMarker marker, int slot) => marker.GlobalPosition + marker.SlotOffset(slot);

    private static Node3D Delivered(OrderResult result)
    {
        AssertBool(result.Succeeded).OverrideFailureMessage($"the order was not delivered: {result.Status}").IsTrue();
        return result.Spawned!;
    }

    private static void AssertAt(Node3D item, Vector3 expected) =>
        AssertBool(item.GlobalPosition.IsEqualApprox(expected))
            .OverrideFailureMessage($"{item.Name} landed at {item.GlobalPosition}, expected {expected}")
            .IsTrue();

    // On the ground of a cell other than the first, which the body standing there takes.
    private static void AssertOnALaterCell(Node3D item, DeliveryMarker marker)
    {
        var later = Enumerable.Range(1, marker.SlotCount - 1).Select(slot => Cell(marker, slot));
        AssertBool(later.Any(cell => item.GlobalPosition.IsEqualApprox(cell)))
            .OverrideFailureMessage($"{item.Name} landed at {item.GlobalPosition}, on no later ground cell")
            .IsTrue();
    }

    private static void AssertNoOverlap(Node3D delivered, Node3D standing)
    {
        var mine = SolidBoxes(delivered);
        var theirs = SolidBoxes(standing);
        AssertBool(mine.Length > 0 && theirs.Length > 0).IsTrue();
        AssertBool(mine.Any(box => theirs.Any(other => box.Intersects(other))))
            .OverrideFailureMessage($"{delivered.Name} at {delivered.GlobalPosition} overlaps {standing.Name}")
            .IsFalse();
    }

    // World bounds of the solid box shapes directly under a body.
    private static Aabb[] SolidBoxes(Node3D body) =>
        body.GetChildren()
            .OfType<CollisionShape3D>()
            .Where(collider => !collider.Disabled && collider.Shape is BoxShape3D)
            .Select(collider => collider.GlobalTransform * Centred(((BoxShape3D)collider.Shape).Size))
            .ToArray();

    private static Aabb Centred(Vector3 size) => new(-size / 2f, size);
}
