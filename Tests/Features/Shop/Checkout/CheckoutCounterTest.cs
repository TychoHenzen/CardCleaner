using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
[RequireGodotRuntime]
public class CheckoutCounterTest
{
    private const int StartingBalance = CheckoutCounterRig.StartingBalance;
    private const float XzTolerance = 0.01f;
    private const int MaxProcessFrames = 10;

    private IMoneyAccount _money = null!;
    private CheckoutCounter _counter = null!;
    private Marker3D[] _slots = null!;
    private Marker3D[] _itemSpots = null!;

    [BeforeTest]
    public async Task Setup()
    {
        var rig = await CheckoutCounterRig.Create();
        _money = rig.Money;
        _counter = rig.Counter;
        _slots = rig.Slots;
        _itemSpots = rig.ItemSpots;
    }

    [AfterTest]
    public static void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public void CustomersGetQueueSlotsInArrivalOrder()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 4);
        var third = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        var fourth = new FakeCheckoutCustomer(PaymentMethod.Card, 6);

        _counter.Checkout(first);
        _counter.Checkout(second);
        _counter.Checkout(third);
        _counter.Checkout(fourth);

        AssertThat(first.Spots.Count).IsEqual(1);
        AssertThat(first.Spots[0]).IsEqual(SlotSpot(0));
        AssertThat(second.Spots[0]).IsEqual(SlotSpot(1));
        AssertThat(third.Spots[0]).IsEqual(SlotSpot(2));
        AssertThat(fourth.Spots.Count).IsEqual(1);
        AssertThat(fourth.Spots[0]).IsEqual(SlotSpot(2));
    }

    [TestCase]
    public void FrontBasketIsLaidOnTheCounter()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);

        _counter.Checkout(customer);

        AssertThat(ReferenceEquals(_counter.Front, customer)).IsTrue();
        var props = PropsOf(_counter);
        AssertThat(props.Count).IsEqual(2);
        AssertThat(XzDistance(PropFor(props, 0).GlobalPosition, _itemSpots[0].GlobalPosition) < XzTolerance).IsTrue();
        AssertThat(XzDistance(PropFor(props, 1).GlobalPosition, _itemSpots[1].GlobalPosition) < XzTolerance).IsTrue();
    }

    [TestCase]
    public void CorrectCardPaymentAddsTheTotalOnceFreesPropsAndAdvances()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        _counter.Checkout(first);
        _counter.Checkout(second);
        var props = PropsOf(_counter);
        _counter.Scan(0);
        _counter.Scan(1);

        AssertThat(_counter.PayCard(7)).IsTrue();
        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
        AssertThat(_counter.PayCard(7)).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
        AssertThat(first.LeaveCount).IsEqual(1);
        AssertThat(props.All(prop => prop.IsQueuedForDeletion())).IsTrue();
        AssertThat(ReferenceEquals(_counter.Front, second)).IsTrue();
        AssertThat(second.Spots[^1]).IsEqual(SlotSpot(0));
    }

    [TestCase]
    public async Task WaitingFalseCustomerIsDroppedWithoutPayment()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        var ended = 0;
        _counter.SessionEnded += () => ended++;
        _counter.Checkout(first);
        _counter.Checkout(second);

        first.Waiting = false;
        // The counter drops the customer in its _Process, which may run a frame after SyncProcessFrame resolves.
        await BoundedWait.ProcessFramesUntil(() => ReferenceEquals(_counter.Front, second), MaxProcessFrames);

        AssertThat(ReferenceEquals(_counter.Front, second)).IsTrue();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
        AssertThat(ended).IsEqual(1);
    }

    [TestCase]
    public async Task TheCounterIsAimableOnlyWhileAPaymentIsWaiting()
    {
        const uint interactionLayer = 4;
        AssertThat(_counter.CollisionLayer & interactionLayer).IsEqual(0u);

        _counter.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        await ISceneRunner.SyncProcessFrame;
        AssertThat(_counter.CollisionLayer & interactionLayer).IsEqual(0u);

        _counter.Scan(0);
        _counter.Scan(1);
        await ISceneRunner.SyncProcessFrame;
        AssertThat(_counter.CollisionLayer & interactionLayer).IsEqual(interactionLayer);
        // The physical layer is kept throughout, so the counter still blocks bodies.
        AssertThat(_counter.CollisionLayer & 1u).IsEqual(1u);
    }

    [TestCase]
    public void PropsShowTheCustomersCopiesOfItsItemsAndStackByTheirHeight()
    {
        var card = new Node3D();
        card.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.45f, 0.005f) } });
        var look = StockItemLook.Capture(card)!;
        card.Free();
        var customer = new LookingCustomer(new[] { 3, 4, 5 }, look, null);

        _counter.Checkout(customer);

        var props = PropsOf(_counter);
        AssertThat(ReferenceEquals(PropFor(props, 0).Look, look)).IsTrue();
        AssertThat(PropFor(props, 0).IsAncestorOf(look.Node)).IsTrue();
        AssertThat(PropFor(props, 1).Look).IsNull();
        AssertThat(PropFor(props, 0).Size.Y).IsLess(0.06f);
        AssertThat(customer.TakeBasketLooks().Count).IsEqual(0);
    }

    [TestCase]
    public async Task ScanningTheBottomOfAStackSettlesThePropsAboveIt()
    {
        // Three items on two spots: items 0 and 2 share spot 0, so item 2 stands on item 0.
        _counter.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4, 5));
        var props = PropsOf(_counter);
        var above = PropFor(props, 2);
        var before = above.Position.Y;

        using (FastClock.Start())
        {
            _counter.Scan(0);
            await BoundedWait.ProcessFramesUntil(() => above.Position.Y < before, MaxProcessFrames);
        }

        AssertThat(PropFor(props, 0).Scanned).IsTrue();
        AssertThat(above.Position.Y).IsLess(before);
    }

    [TestCase]
    public void TheRegisterDisplayShowsWhatTheSaleSays()
    {
        _counter.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));

        AssertThat(_counter.Display!.Text).IsEqual(_counter.Model.StatusText);
        AssertThat(_counter.PayCard(1)).IsFalse();
        AssertThat(_counter.Display!.Text).IsEqual(_counter.Model.StatusText);
    }

    private QueueSpot SlotSpot(int index)
    {
        var position = _slots[index].GlobalPosition;
        return new QueueSpot(position.X, position.Y, position.Z);
    }

    private static List<CheckoutItemProp> PropsOf(Node parent) =>
        parent.GetChildren().OfType<CheckoutItemProp>().ToList();

    private static CheckoutItemProp PropFor(List<CheckoutItemProp> props, int itemId) =>
        props.Single(prop => prop.ItemId == itemId);

    private static float XzDistance(Vector3 a, Vector3 b) => new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z));

    /// <summary>A card-paying customer that kept a copy of some of its items, as a real customer does.</summary>
    private sealed class LookingCustomer(int[] prices, params StockItemLook?[] looks) : ICheckoutCustomer, IBasketLooks
    {
        private readonly FakeCheckoutCustomer _inner = new(PaymentMethod.Card, prices);
        private IReadOnlyList<StockItemLook?> _looks = looks;

        public CheckoutBasket Basket => _inner.Basket;

        public PaymentMethod Method => _inner.Method;

        public bool Waiting => _inner.Waiting;

        public void QueueAt(QueueSpot spot) => _inner.QueueAt(spot);

        public void Leave() => _inner.Leave();

        public IReadOnlyList<StockItemLook?> TakeBasketLooks()
        {
            var taken = _looks;
            _looks = new List<StockItemLook?>();
            return taken;
        }
    }
}
