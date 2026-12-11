using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CardCleaner.Tests.TestUtilities.DefaultDeliveryGrid;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Scripts.Features.Shop.Screens;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The Furniture app's click path with real mouse input: the PC opens on the screen, the Furniture icon opens the
///     app, which lists the card table, and Checkout delivers its furniture box to the delivery point, or refuses it
///     when the balance is short. The delivered box unpacks into the card table.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FurnitureAppSceneTest
{
    private const string DesktopViewportPath = "PcDesktopViewport";
    private const string ShelfUnitName = "Card table";
    private const string ShelfUnitId = "shelf_unit";
    private const string ShelfUnitPriceText = "$120";
    private const int CardTablePlaces = 8;
    private const int UnaffordableBalance = 50;
    private static readonly Vector2I RootWindowSize = new(1280, 720);

    private Node3D _shop = null!;
    private ScreenTerminal _terminal = null!;
    private StockApp _furnitureApp = null!;
    private Button _furnitureIcon = null!;
    private PcScreen _screen = null!;
    private IMoneyAccount _money = null!;
    private Window _root = null!;
    private FurniturePlacementController _controller = null!;
    private TreeInjection _injection = null!;
    private Vector2I _originalRootSize;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopOrderingRig.LoadShopWithServices();
        _terminal = _shop.GetNode<ScreenTerminal>("World/Markers/PcLocation/PcTerminal");
        _furnitureApp = _shop.GetNode<StockApp>($"{DesktopViewportPath}/FurnitureApp");
        _furnitureIcon = _shop.GetNode<Button>($"{DesktopViewportPath}/PcDesktop/Icons/FurnitureIcon");
        _screen = PcScreen.From(_shop);
        _money = _shop.GetNode<MoneyService>("Services/MoneyService").Model;
        // In the game the autoload injects the controller and registers it as the placement service.
        _controller = _shop.GetNode<FurniturePlacementController>("Services/FurniturePlacement");
        TestServices.Inject(_controller);
        TestServices.Container.RegisterSingleton<IFurniturePlacement>(_controller);
        AddNode(_shop);
        _root = _shop.GetTree().Root;
        // And it injects every dependent that enters the tree later, such as a delivered box.
        _injection = new TreeInjection(_root.GetTree());
        _originalRootSize = _root.Size;
        // A headless window is 64 x 64, which would collapse the desktop layout; mouse positions need the real size.
        _root.Size = RootWindowSize;
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public void Teardown()
    {
        _root.Size = _originalRootSize;
        _injection.Dispose();
        _controller.Cancel();
        TestServices.Reset();
        _root.RemoveChild(_shop);
        _shop.Free();
    }

    [TestCase]
    public async Task BuyingAShelfUnitDeliversAFurnitureBox()
    {
        var world = _shop.GetNode("World");
        var delivery = _shop.GetNode<Marker3D>("World/Markers/DeliveryPoint").GlobalPosition;
        var balance = _money.Balance;
        var price = ShelfUnitPrice();
        var before = world.GetChildCount();

        await OpenFurnitureApp();
        await AddAndCheckOutShelfUnit();

        AssertThat(_money.Balance).IsEqual(balance - price);
        AssertThat(world.GetChildCount()).IsEqual(before + 1);
        var delivered = world.GetChild(before) as FurnitureBox;
        AssertBool(delivered != null).IsTrue();
        AssertBool(delivered!.IsInGroup(FurnitureBox.GroupName)).IsTrue();
        AssertString(delivered.Item!.Id).IsEqual(ShelfUnitId);
        AssertDeliveredInSlots(world, before, delivery);
        // The cart rows of the app are queued for deletion; the last frame lets those frees run before the test ends.
        await ISceneRunner.SyncPhysicsFrame;
    }

    // E3: the app lists the card table by that name at 120.
    [TestCase]
    public async Task E3_TheFurnitureAppListsTheCardTableAt120()
    {
        await OpenFurnitureApp();

        var labels = LabelsOf(PanelFor(_furnitureApp, ShelfUnitName)).Select(label => label.Text).ToList();
        AssertThat(labels).Contains(ShelfUnitPriceText);
        AssertThat(ShelfUnitPrice()).IsEqual(120);
        await ISceneRunner.SyncPhysicsFrame;
    }

    [TestCase]
    public async Task AnUnaffordableShelfUnitDeliversNothing()
    {
        AssertBool(_money.TrySpend(_money.Balance - UnaffordableBalance)).IsTrue();
        var world = _shop.GetNode("World");
        var before = world.GetChildCount();

        await OpenFurnitureApp();
        await AddAndCheckOutShelfUnit();

        AssertThat(_money.Balance).IsEqual(UnaffordableBalance);
        AssertThat(world.GetChildCount()).IsEqual(before);
        await ISceneRunner.SyncPhysicsFrame;
    }

    [TestCase]
    public async Task BuyThenPlaceEndsWithARealShelf()
    {
        var world = _shop.GetNode("World");
        var furniture = _shop.GetNode<Node3D>("World/Furniture");
        // The camera aim is not driven headless, so the pose is set with AimAt.
        _controller.AimOverride = true;
        var before = world.GetChildCount();
        var standing = furniture.GetChildCount();

        await OpenFurnitureApp();
        await AddAndCheckOutShelfUnit();

        var box = (FurnitureBox)world.GetChild(before);
        // The player's real path: the injected box hands itself to the placement service.
        AssertBool(box.CanInteract).IsTrue();
        AssertThat(box.Prompt).IsEqual($"Unbox and place {ShelfUnitName}");
        box.Interact();
        AssertBool(_controller.IsActive).IsTrue();
        _controller.AimAt(4f, 8f);
        AssertBool(_controller.Confirm()).IsTrue();

        AssertThat(furniture.GetChildCount()).IsEqual(standing + 1);
        var placed = (PlacedFurniture)furniture.GetChild(standing);
        var table = placed.GetNodeOrNull<CardShelf>(PlacedFurniture.ContentName);
        AssertBool(table != null).IsTrue();
        // E3: the box unpacks into the card table: eight places on its one top.
        AssertThat(table!.Levels.Count()).IsEqual(1);
        AssertThat(table.SlotCount).IsEqual(CardTablePlaces);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
        AssertBool(GodotObject.IsInstanceValid(box)).IsFalse();
    }

    private async Task OpenFurnitureApp()
    {
        _terminal.Interact();
        await _screen.Click(_furnitureIcon);
        AssertBool(_furnitureApp.Visible).IsTrue();
    }

    private async Task AddAndCheckOutShelfUnit()
    {
        await _screen.Click(AddButtonFor(_furnitureApp, ShelfUnitName));
        var checkout = FindButtonWithText(_furnitureApp, "Checkout");
        AssertBool(checkout != null && !checkout.Disabled).IsTrue();
        await _screen.Click(checkout!);
    }

    private int ShelfUnitPrice() => _furnitureApp.Catalog!.Items.First(item => item.Id == ShelfUnitId).Price;

    // Copied from ShopStockAppClickPathSceneTest: each box lands in its own delivery slot, within 1 cm of the slot.
    private static void AssertDeliveredInSlots(Node world, int before, Vector3 delivery)
    {
        var delivered = world.GetChildren().Skip(before).Cast<Node3D>().ToList();
        for (var slot = 0; slot < delivered.Count; slot++)
            AssertBool(delivered[slot].GlobalPosition.DistanceTo(delivery + SlotOffset(slot)) < 0.01f)
                .IsTrue();
    }

    // Copied from ShopStockAppClickPathSceneTest: the Add button of the card whose title label reads displayName.
    private static Button AddButtonFor(Node app, string displayName) =>
        FindButtonWithText(PanelFor(app, displayName), "Add")
        ?? throw new System.InvalidOperationException($"No Add button for {displayName}");

    // The app's card whose title label reads displayName and which has an Add button.
    private static PanelContainer PanelFor(Node app, string displayName) =>
        app.FindChildren("*", "PanelContainer", true, false).OfType<PanelContainer>()
            .FirstOrDefault(panel => LabelsOf(panel).Any(label => label.Text == displayName)
                                     && FindButtonWithText(panel, "Add") != null)
        ?? throw new System.InvalidOperationException($"No card for {displayName}");

    private static IEnumerable<Label> LabelsOf(Node panel) =>
        panel.FindChildren("*", "Label", true, false).OfType<Label>();

    // Copied from ShopStockAppClickPathSceneTest.
    private static Button? FindButtonWithText(Node root, string text)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Button button && button.Text == text)
                return button;
            var found = FindButtonWithText(child, text);
            if (found != null)
                return found;
        }
        return null;
    }
}
