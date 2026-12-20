using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Checkout;

/// <summary>The sale at the counter without its body: queue, session, scanning, payment and its events.</summary>
[TestSuite]
public class CheckoutDeskTest
{
    private const int StartingBalance = CheckoutDeskRig.StartingBalance;

    private IMoneyAccount _money = null!;
    private ICheckoutDesk _desk = null!;

    [BeforeTest]
    public void Setup()
    {
        var rig = new CheckoutDeskRig();
        _money = rig.Money;
        _desk = rig.Desk;
    }

    [TestCase]
    public void CustomersGetQueueSlotsInArrivalOrder()
    {
        var customers = new[] { 3, 4, 5, 6 }.Select(price => new FakeCheckoutCustomer(PaymentMethod.Card, price))
            .ToArray();

        foreach (var customer in customers)
            _desk.Checkout(customer);

        AssertThat(customers[0].Spots.Count).IsEqual(1);
        AssertThat(customers[0].Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(0));
        AssertThat(customers[1].Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(1));
        AssertThat(customers[2].Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(2));
        AssertThat(customers[3].Spots.Count).IsEqual(1);
        AssertThat(customers[3].Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(2));
    }

    [TestCase]
    public void CustomersBeyondTheLastSlotShareItAndAdvanceWhenAPlaceFrees()
    {
        var customers = Enumerable.Range(0, 5).Select(_ => new FakeCheckoutCustomer(PaymentMethod.Card, 3)).ToList();
        customers.ForEach(_desk.Checkout);

        AssertThat(customers.All(customer => customer.Spots.Count == 1)).IsTrue();
        AssertThat(customers[4].Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(2));

        _desk.Scan(0);
        AssertThat(_desk.PayCard(3)).IsTrue();

        AssertThat(customers[3].Spots[^1]).IsEqual(CheckoutDeskRig.SpotAt(2));
        AssertThat(customers[2].Spots[^1]).IsEqual(CheckoutDeskRig.SpotAt(1));
        AssertThat(customers[1].Spots[^1]).IsEqual(CheckoutDeskRig.SpotAt(0));
    }

    [TestCase]
    public void SameCustomerTwiceIsIgnored()
    {
        var repeated = new FakeCheckoutCustomer(PaymentMethod.Card, 3);
        var later = new FakeCheckoutCustomer(PaymentMethod.Card, 5);

        _desk.Checkout(repeated);
        _desk.Checkout(repeated);
        _desk.Checkout(later);

        // Queued once, so the later customer is second in line and takes slot 1, not slot 2.
        AssertThat(later.Spots.Count).IsEqual(1);
        AssertThat(later.Spots[0]).IsEqual(CheckoutDeskRig.SpotAt(1));
    }

    [TestCase]
    public void PayingForACustomerWhoAlreadyLeftTakesNothingAndDropsThem()
    {
        var gone = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var next = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        _desk.Checkout(gone);
        _desk.Checkout(next);
        _desk.Scan(0);
        _desk.Scan(1);

        gone.Waiting = false;

        AssertThat(_desk.PayCard(7)).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
        AssertThat(gone.LeaveCount).IsEqual(0);
        AssertThat(ReferenceEquals(_desk.Front, next)).IsTrue();
    }

    [TestCase]
    public void WaitingFalseCustomerIsDroppedWithoutPaymentOnTheNextTick()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        var ended = 0;
        _desk.SessionEnded += () => ended++;
        _desk.Checkout(first);
        _desk.Checkout(second);

        first.Waiting = false;
        _desk.Tick();

        AssertThat(ReferenceEquals(_desk.Front, second)).IsTrue();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
        AssertThat(ended).IsEqual(1);
    }

    [TestCase]
    public void FrontBasketIsOfferedToTheTrayWithItsItems()
    {
        var laid = new List<CheckoutItem>();
        _desk.BasketLaid += (items, _) => laid.AddRange(items);
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);

        _desk.Checkout(customer);

        AssertThat(ReferenceEquals(_desk.Front, customer)).IsTrue();
        AssertThat(laid.Count).IsEqual(2);
        AssertThat(laid[0]).IsEqual(new CheckoutItem(0, 3));
        AssertThat(laid[1]).IsEqual(new CheckoutItem(1, 4));
    }

    [TestCase]
    public void ScanMarksAnItemOnceAndRejectsRepeatAndStranger()
    {
        var raised = 0;
        var scanned = new List<int>();
        _desk.PaymentReady += _ => raised++;
        _desk.ItemScanned += scanned.Add;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));

        AssertThat(_desk.Scan(0)).IsTrue();
        AssertThat(_desk.Scan(0)).IsFalse();
        AssertThat(_desk.Scan(9)).IsFalse();
        AssertThat(raised).IsEqual(0);
        AssertThat(_desk.Scan(1)).IsTrue();
        AssertThat(raised).IsEqual(1);
        AssertThat(scanned.SequenceEqual(new[] { 0, 1 })).IsTrue();
    }

    [TestCase]
    public void PaymentBeforeAllScannedIsRejected()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);

        AssertThat(_desk.PayCard(7)).IsFalse();
        AssertThat(_desk.PayCash(new[] { 1 })).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
    }

    [TestCase]
    public void WrongCardTotalIsRejected()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCard(8)).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
        AssertThat(_desk.Session!.State).IsEqual(CheckoutState.AwaitingPayment);
        AssertThat(_desk.StatusText).Contains("Wrong total");
    }

    [TestCase]
    public void WrongChangeIsRejected()
    {
        // Total 7, tendered 10, so the change due is 3.
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCash(new[] { 1, 1 })).IsFalse();
        AssertThat(_desk.PayCash(new[] { 5 })).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance);
    }

    [TestCase]
    public void CorrectCardPaymentAddsTheTotalOnceClearsTheTrayAndAdvances()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 5);
        var cleared = 0;
        _desk.BasketCleared += () => cleared++;
        _desk.Checkout(first);
        _desk.Checkout(second);
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCard(7)).IsTrue();
        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
        AssertThat(_desk.PayCard(7)).IsFalse();
        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
        AssertThat(first.LeaveCount).IsEqual(1);
        AssertThat(cleared).IsEqual(1);
        AssertThat(ReferenceEquals(_desk.Front, second)).IsTrue();
        AssertThat(second.Spots[^1]).IsEqual(CheckoutDeskRig.SpotAt(0));
    }

    [TestCase]
    public void CorrectCashPaymentWithExactChangeIsAccepted()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCash(new[] { 1, 1, 1 })).IsTrue();
        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
    }

    [TestCase]
    public void BasketTheSessionRejectsIsSentAwayUnpaid()
    {
        // A zero-priced offer makes CheckoutSession throw, so the desk must send this customer away.
        var rejected = new FakeCheckoutCustomer(PaymentMethod.Card, 0, 4);
        var next = new FakeCheckoutCustomer(PaymentMethod.Card, 5);

        _desk.Checkout(rejected);
        _desk.Checkout(next);

        AssertThat(rejected.LeaveCount).IsEqual(1);
        AssertThat(_money.Balance).IsEqual(StartingBalance);
        AssertThat(ReferenceEquals(_desk.Front, next)).IsTrue();
        AssertThat(_desk.Session).IsNotNull();
    }

    [TestCase]
    public void InteractRaisesPaymentReadyOnlyWhileAwaitingPayment()
    {
        var raised = 0;
        _desk.PaymentReady += _ => raised++;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));

        AssertThat(_desk.CanInteract).IsFalse();
        _desk.Interact();
        AssertThat(raised).IsEqual(0);

        _desk.Scan(0);
        _desk.Scan(1);
        AssertThat(raised).IsEqual(1);
        AssertThat(_desk.CanInteract).IsTrue();
        _desk.Interact();
        AssertThat(raised).IsEqual(2);
    }

    [TestCase]
    public void ChangedIsRaisedWhenThePaymentBecomesAwaitedSoTheLayerFollowsAtOnce()
    {
        var awaited = new List<bool>();
        _desk.Changed += () => awaited.Add(_desk.CanInteract);
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);
        AssertThat(awaited.Last()).IsFalse();

        _desk.Scan(1);

        AssertThat(awaited.Contains(true)).IsTrue();
    }

    [TestCase]
    public void StatusTextShowsTheSalesStepAndTheLastMessage()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);
        _desk.PayCard(8);

        AssertThat(_desk.StatusText).IsEqual(CheckoutCounterText.For(_desk.Session, false, "Wrong total"));
    }

    [TestCase]
    public void WithoutARegisterNothingCanBeScannedOrPaid()
    {
        _desk.Money = null;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));

        AssertThat(_desk.Scan(0)).IsFalse();
        AssertThat(_desk.StatusText).Contains(CheckoutPaymentGuard.UnavailableMessage);
    }
}
