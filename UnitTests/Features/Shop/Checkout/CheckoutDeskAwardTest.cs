using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Checkout;

/// <summary>
///     The shop XP award at checkout: one award per paid basket of the total paid, and none for any payment that
///     takes nothing. Each arrangement is the one the desk suite uses for the same rejection.
/// </summary>
[TestSuite]
public class CheckoutDeskAwardTest
{
    private const int StartingBalance = CheckoutDeskRig.StartingBalance;

    private IMoneyAccount _money = null!;
    private ICheckoutDesk _desk = null!;
    private OpenProgression _progression = null!;

    [BeforeTest]
    public void Setup()
    {
        var rig = new CheckoutDeskRig();
        _money = rig.Money;
        _desk = rig.Desk;
        _progression = rig.Progression;
    }

    [TestCase]
    public void CardPaymentAwardsTheTotalOnce()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 5));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCard(7)).IsTrue();
        AssertThat(_desk.PayCard(7)).IsFalse();

        AssertThat(_progression.Awards.Count).IsEqual(1);
        AssertThat(_progression.Awards[0]).IsEqual(7);
    }

    [TestCase]
    public void CashPaymentAwardsTheTotal()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCash(new[] { 1, 1, 1 })).IsTrue();

        AssertThat(_progression.Awards.Count).IsEqual(1);
        AssertThat(_progression.Awards[0]).IsEqual(7);
    }

    [TestCase]
    public void WrongTotalAwardsNothing()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCard(8)).IsFalse();

        AssertThat(_progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void PaymentBeforeAllScannedAwardsNothing()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);

        AssertThat(_desk.PayCard(7)).IsFalse();
        AssertThat(_desk.PayCash(new[] { 1 })).IsFalse();

        AssertThat(_progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void DepartedCustomerAwardsNothing()
    {
        var gone = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(gone);
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 5));
        _desk.Scan(0);
        _desk.Scan(1);
        gone.Waiting = false;

        AssertThat(_desk.PayCard(7)).IsFalse();

        AssertThat(_progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void RejectedBasketAwardsNothing()
    {
        // A zero-priced offer makes CheckoutSession throw, so the counter sends this customer away unpaid.
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 0, 4));
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 5));

        AssertThat(_progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void MissingProgressionStillPays()
    {
        _desk.Progression = null;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        _desk.Scan(0);
        _desk.Scan(1);

        AssertThat(_desk.PayCard(7)).IsTrue();

        AssertThat(_money.Balance).IsEqual(StartingBalance + 7);
        AssertThat(_progression.Awards.Count).IsEqual(0);
    }
}
