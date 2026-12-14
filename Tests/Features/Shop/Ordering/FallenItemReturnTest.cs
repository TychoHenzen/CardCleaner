using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.Features.SaveSlots;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using Newtonsoft.Json.Linq;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Features.Shop.Ordering;

/// <summary>
///     A card, booster, booster box, cardboard box or card pile that falls below the world's limit comes back upright
///     onto its own cell of the delivery area within three physics frames, as the same node with its price and
///     contents, so a save made after it holds no position below the limit. A held card, a card above the limit and
///     every card while no delivery area is set stay where they are; an item the full area has no cell for is let go
///     over the marker at its stack height. The shop runs one return under its scene root.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FallenItemReturnTest
{
    private const string ShopScene = "res://Scenes/Gameplay/ShopScene.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private const string PackScene = "res://Scenes/Shop/Items/Pack.tscn";
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private const float Tolerance = 0.001f;
    private const float BelowLimit = -60f;
    private const int PileSeed = 1234;

    private static readonly Vector3 MarkerAt = new(5f, 0f, 0f);
    private static readonly Vector3 Tumbled = new(0.3f, 0.6f, 0.9f);

    private Node3D _world = null!;
    private DeliveryMarker _marker = null!;
    private FallenItemReturn _return = null!;

    [BeforeTest]
    public void Setup()
    {
        TestServices.Reset();
        _world = AddNode(new Node3D());
        var floor = new StaticBody3D { Name = "Floor", Position = new Vector3(MarkerAt.X, -0.1f, 0f) };
        floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 0.2f, 6f) } });
        _world.AddChild(floor);
        _marker = new DeliveryMarker
        {
            Name = "Delivery", Columns = 4, Rows = 3, CellSize = new Vector2(0.9f, 0.9f), MaxStackHeight = 1.5f,
            Position = MarkerAt
        };
        _world.AddChild(_marker);
        _return = new FallenItemReturn { Name = "FallenItems", DeliveryPoint = _marker };
        _world.AddChild(_return);
    }

    [AfterTest]
    public static void Cleanup() => TestServices.Reset();

    [TestCase]
    public async Task EveryKindOfFallenItemLandsUprightOnItsOwnDeliveryCellWithinThreePhysicsFrames()
    {
        var items = DropEveryKind();

        AssertThat(await BoundedWait.PhysicsFrames(3)).IsNull();

        var cells = items.Select(item => NearestCell(item.GlobalPosition)).ToList();
        AssertThat(cells.Distinct().Count()).IsEqual(items.Count);
        foreach (var (item, cell) in items.Zip(cells))
        {
            var centre = _marker.GlobalPosition + _marker.SlotOffset(cell);
            var flat = new Vector2(item.GlobalPosition.X - centre.X, item.GlobalPosition.Z - centre.Z);
            AssertThat(flat.Length()).IsLessEqual(0.05f);
            AssertThat(item.GlobalPosition.Y).IsBetween(-0.05f, 0.1f);
            AssertThat(item.GlobalRotation).IsEqualApprox(Vector3.Zero, new Vector3(0.02f, 0.02f, 0.02f));
        }
    }

    [TestCase]
    public async Task AReturnedItemKeepsItsPriceContentsAndPileSeed()
    {
        var items = DropEveryKind();

        AssertThat(await BoundedWait.PhysicsFrames(3)).IsNull();

        AssertBool(items.All(item => item.IsInsideTree() && item.GetParent() == _world)).IsTrue();
        AssertThat(((CardController)items[0]).ShopPrice).IsEqual(7);
        AssertThat(((CardContainer)items[1]).ShopPrice).IsEqual(5);
        AssertThat(((CardContainer)items[2]).ShopPrice).IsEqual(30);
        AssertBool(((CardContainer)items[3]).Storage!.IsFresh).IsTrue();
        var pile = (CardBundle)items[4];
        AssertThat(pile.PileSeed).IsEqual(PileSeed);
        AssertThat(pile.Count).IsEqual(3);
    }

    [TestCase]
    public async Task ASaveMadeAfterTheReturnHoldsNoPositionBelowTheLimit()
    {
        DropEveryKind();
        var service = new GameSaveService(new InMemorySlotFileSystem(), SaveWorld.SlotNamed("fallen"))
        {
            AutoLoadOnStart = false
        };
        _world.AddChild(TestServices.Inject(service));
        var save = new NodeSave();

        AssertThat(await BoundedWait.PhysicsFrames(3)).IsNull();
        service.Save(save);

        var heights = JToken.Parse(SaveExtension.SerializeObject(save.Properties)).SelectTokens("$..y")
            .Select(token => token.Value<float>()).ToList();
        AssertThat(heights.Count).IsEqual(10);
        AssertThat(heights.Min()).IsGreaterEqual(-50f);
    }

    [TestCase]
    public async Task AHeldCardAndACardAboveTheLimitAreLeftAlone()
    {
        var eye = new Camera3D { Name = "Eye" };
        _world.AddChild(eye);
        eye.GlobalPosition = new Vector3(0f, BelowLimit, 0f);
        var held = ShopTestCards.Create(null);
        eye.AddChild(held);
        // A hand holds its cards frozen and off every layer; the card's own _Ready puts it on a layer first.
        held.Freeze = true;
        held.CollisionLayer = 0;
        var above = Drop(ShopTestCards.Create(null), new Vector3(1f, -10f, 0f));

        AssertThat(await BoundedWait.PhysicsFrames(3)).IsNull();

        AssertObject(held.GetParent()).IsSame(eye);
        AssertThat(held.GlobalPosition).IsEqualApprox(new Vector3(0f, BelowLimit, 0f),
            new Vector3(Tolerance, Tolerance, Tolerance));
        AssertThat(above.GlobalPosition.Y).IsLess(-9.9f);
        AssertThat(above.GlobalPosition.X).IsEqualApprox(1f, Tolerance);
    }

    [TestCase]
    public void AnItemTheFullAreaHasNoCellForIsLetGoOverTheMarkerAtItsStackHeight()
    {
        _marker.Columns = 1;
        _marker.Rows = 1;
        var card = Drop(ShopTestCards.Create(null), new Vector3(0f, BelowLimit, 0f));
        var box = Drop(Container(BoxScene), new Vector3(1f, BelowLimit, 0f));

        _return.ReturnFallen();

        AssertThat(card.GlobalPosition).IsEqualApprox(MarkerAt, new Vector3(Tolerance, Tolerance, Tolerance));
        AssertThat(box.GlobalPosition).IsEqualApprox(MarkerAt + Vector3.Up * 1.5f,
            new Vector3(Tolerance, Tolerance, Tolerance));
    }

    [TestCase]
    public void ADeliveredItemThatFellIsReturnedOntoTheEmptyCellItFellThroughAtLiftZero()
    {
        var cell = _marker.GlobalPosition + _marker.SlotOffset(0);
        var card = FallThroughDelivered(cell);

        _return.ReturnFallen();

        AssertThat(card.GlobalPosition).IsEqualApprox(cell, new Vector3(Tolerance, Tolerance, Tolerance));
    }

    [TestCase]
    public void ADeliveredItemThatFellFromTheOnlyCellIsReturnedOntoItNotStackedOnItsFallenSelf()
    {
        _marker.Columns = 1;
        _marker.Rows = 1;
        var cell = _marker.GlobalPosition + _marker.SlotOffset(0);
        var card = FallThroughDelivered(cell);

        _return.ReturnFallen();

        AssertThat(card.GlobalPosition).IsEqualApprox(cell, new Vector3(Tolerance, Tolerance, Tolerance));
    }

    [TestCase]
    public async Task WithoutADeliveryPointAFallenCardKeepsFalling()
    {
        _return.DeliveryPoint = null;
        var card = Drop(ShopTestCards.Create(null), new Vector3(0f, BelowLimit, 0f));

        AssertThat(await BoundedWait.PhysicsFrames(3)).IsNull();

        AssertThat(card.GlobalPosition.Y).IsLess(BelowLimit + Tolerance);
    }

    [TestCase]
    public static void TheShopReturnsFallenItemsToItsStockDeliveryArea()
    {
        var state = GD.Load<PackedScene>(ShopScene).GetState();
        var returns = Enumerable.Range(0, state.GetNodeCount())
            .Where(node => Property(state, node, "script") is { } script
                           && script.As<Script>().ResourcePath.EndsWith("/FallenItemReturn.cs"))
            .ToList();

        AssertThat(returns).HasSize(1);
        AssertString(state.GetNodePath(returns[0], forParent: true).ToString()).IsEqual(".");
        AssertString(Property(state, returns[0], "DeliveryPoint")?.AsNodePath().ToString())
            .IsEqual("../World/Markers/StockDeliveryPoint");
    }

    // One of each kind, in this order: a card priced 7, a booster priced 5, a booster box priced 30, a fresh
    // cardboard box and a pile of three cards, each tumbled and well below the limit.
    private List<RigidBody3D> DropEveryKind()
    {
        var card = ShopTestCards.Create(null);
        card.ShopPrice = 7;
        var booster = Container(BoosterScene);
        booster.ShopPrice = 5;
        var pack = Container(PackScene);
        pack.ShopPrice = 30;
        var pile = CardBundle.Create(CardBundleKind.Pile,
            Enumerable.Range(0, 3).Select(i => new StoredCard(null, i, null)), PileSeed);
        RigidBody3D[] items = [card, booster, pack, Container(BoxScene), pile];
        return items.Select((item, i) => Drop(item, new Vector3(i, BelowLimit, 0f))).ToList();
    }

    // A card the marker delivered onto the cell at <cell>, then dropped straight down to below the limit.
    private CardController FallThroughDelivered(Vector3 cell)
    {
        var card = Drop(ShopTestCards.Create(null), cell);
        _marker.Track(card);
        card.GlobalPosition = new Vector3(cell.X, BelowLimit, cell.Z);
        return card;
    }

    private static CardContainer Container(string scenePath) =>
        TestServices.Inject(GD.Load<PackedScene>(scenePath).Instantiate<CardContainer>());

    private T Drop<T>(T item, Vector3 at) where T : RigidBody3D
    {
        _world.AddChild(item);
        item.GlobalPosition = at;
        item.Rotation = Tumbled;
        return item;
    }

    private int NearestCell(Vector3 at) =>
        Enumerable.Range(0, _marker.SlotCount)
            .OrderBy(slot => (_marker.GlobalPosition + _marker.SlotOffset(slot) - at).Length())
            .First();

    private static Variant? Property(SceneState state, int node, string name) =>
        Enumerable.Range(0, state.GetNodePropertyCount(node))
            .Where(property => state.GetNodePropertyName(node, property) == name)
            .Select(property => (Variant?)state.GetNodePropertyValue(node, property))
            .FirstOrDefault();
}
