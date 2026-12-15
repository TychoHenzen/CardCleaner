using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Shop.Pricing;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities;
using Godot;
using static CardCleaner.Tests.Scenes.ShopCustomerRig;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Customers buy from the card display: a customer takes the card in the last occupied place at its market price,
/// whether the row is full or has an empty place in it (#691), and the other cards stay where they lie.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopCustomerCardTableSceneTest
{
    private const string CardShelfScene = "res://Scenes/Shop/Items/Shelf.tscn";

    private ShopCustomerRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await ShopCustomerRig.Create();
    }

    [AfterTest]
    public void Teardown()
    {
        _rig?.Dispose();
        TestServices.Reset();
    }

    [TestCase]
    public async Task CustomerBuysASingleCardFromACardShelf()
    {
        var shelf = await AddCardShelf();
        var card = AddNode(ShopTestCards.Create(new CardSignature()));
        var slot = shelf.Slots.First();
        AssertBool(slot.TryLock(card)).IsTrue();
        var balanceBefore = _rig.Money.Balance;

        var customer = _rig.Spawner.SpawnNow()!;
        await WaitUntil(() => Gone(customer));

        AssertThat(_rig.Money.Balance).IsEqual(balanceBefore + CardValue.MinimumCardPrice);
        AssertBool(slot.HasCards).IsFalse();
    }

    // Keeps (#691): a card display with an empty place between two cards still sells. The customer takes the card in
    // the last occupied place at that card's price, and the card in the first place stays where it lies.
    [TestCase]
    public async Task CustomerBuysTheLastCardFromACardShelfWithAGap()
    {
        var shelf = await AddCardShelf();
        var places = shelf.Levels.First().Seats;
        var kept = AddNode(ShopTestCards.Create(new CardSignature()));
        var sold = AddNode(ShopTestCards.Create(new CardSignature()));
        AssertBool(places[0].TryLock(kept)).IsTrue();
        AssertBool(places[2].TryLock(sold)).IsTrue();
        var balanceBefore = _rig.Money.Balance;

        var customer = _rig.Spawner.SpawnNow()!;
        await WaitUntil(() => Gone(customer));

        AssertThat(_rig.Money.Balance).IsEqual(balanceBefore + CardValue.MinimumCardPrice);
        AssertBool(places[2].HasCards).IsFalse();
        AssertBool(places[1].HasCards).IsFalse();
        AssertBool(places[0].Cards.SingleOrDefault() == kept).IsTrue();
    }

    private async Task<CardShelf> AddCardShelf()
    {
        var shelf = GD.Load<PackedScene>(CardShelfScene).Instantiate<CardShelf>();
        shelf.Position = new Vector3(3f, 0f, 9f);
        _rig.Shop.GetNode("World/Storefront").AddChild(shelf);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
        return shelf;
    }
}
