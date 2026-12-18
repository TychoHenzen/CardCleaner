using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Checkout;

/// <summary>
///     The cashier's claim on the front sale: while a claim stands, the player cannot scan, pay or open the payment
///     screen on that sale, and the claimant's own scans and payments still go through. The basket is two items
///     priced 3 and 4, so the total is 7.
/// </summary>
[TestSuite]
public class CheckoutDeskClaimTest
{
    private const int StartingBalance = CheckoutDeskRig.StartingBalance;
    private const int BasketTotal = 7;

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
    public void TryClaim_refused_without_a_session()
    {
        var cashier = new object();

        AssertThat(_desk.TryClaim(cashier)).IsFalse();
        AssertThat(_desk.IsClaimed).IsFalse();
    }

    [TestCase]
    public void TryClaim_refused_after_the_player_scanned()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        AssertThat(_desk.Scan(0)).IsTrue();

        AssertThat(_desk.TryClaim(new object())).IsFalse();
        AssertThat(_desk.IsClaimed).IsFalse();
    }

    [TestCase]
    public void Second_claim_is_refused()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        var first = new object();
        var second = new object();

        AssertThat(_desk.TryClaim(first)).IsTrue();
        AssertThat(_desk.TryClaim(second)).IsFalse();
    }

    [TestCase]
    public void Player_scan_is_refused_while_claimed_and_says_so()
    {
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        AssertThat(_desk.TryClaim(new object())).IsTrue();

        AssertThat(_desk.Scan(0)).IsFalse();
        AssertThat(_desk.Session!.ScannedCount).IsEqual(0);
        AssertThat(_desk.StatusText).Contains("cashier");
    }

    [TestCase]
    public void Claimed_scans_do_not_raise_PaymentReady()
    {
        var raised = 0;
        _desk.PaymentReady += _ => raised++;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        var cashier = new object();
        AssertThat(_desk.TryClaim(cashier)).IsTrue();

        AssertThat(_desk.Scan(0, cashier)).IsTrue();
        AssertThat(_desk.Scan(1, cashier)).IsTrue();

        AssertThat(_desk.Session!.State).IsEqual(CheckoutState.AwaitingPayment);
        AssertThat(raised).IsEqual(0);
    }

    [TestCase]
    public void Interact_does_not_raise_PaymentReady_while_claimed()
    {
        var raised = 0;
        _desk.PaymentReady += _ => raised++;
        _desk.Checkout(new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4));
        var cashier = new object();
        AssertThat(_desk.TryClaim(cashier)).IsTrue();
        AssertThat(_desk.Scan(0, cashier)).IsTrue();
        AssertThat(_desk.Scan(1, cashier)).IsTrue();

        _desk.Interact();

        AssertThat(raised).IsEqual(0);
    }

    [TestCase]
    public void Claimed_card_payment_adds_the_total_to_money_and_awards_XP_once()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        var cashier = new object();
        AssertThat(_desk.TryClaim(cashier)).IsTrue();
        AssertThat(_desk.Scan(0, cashier)).IsTrue();
        AssertThat(_desk.Scan(1, cashier)).IsTrue();

        AssertThat(_desk.PayCard(BasketTotal, cashier)).IsTrue();

        AssertThat(_money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_progression.Awards.Count).IsEqual(1);
        AssertThat(_progression.Awards[0]).IsEqual(BasketTotal);
        AssertThat(customer.LeaveCount).IsEqual(1);
        AssertThat(_desk.Session).IsNull();
    }

    [TestCase]
    public void Claimed_cash_payment_with_ChangeParts_pays()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4);
        _desk.Checkout(customer);
        var cashier = new object();
        AssertThat(_desk.TryClaim(cashier)).IsTrue();
        AssertThat(_desk.Scan(0, cashier)).IsTrue();
        AssertThat(_desk.Scan(1, cashier)).IsTrue();
        var session = _desk.Session!;
        var change = PaymentRules.ChangeParts(PaymentRules.Change(session.Tendered, session.Total));

        AssertThat(_desk.PayCash(change, cashier)).IsTrue();

        AssertThat(_money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_progression.Awards.Count).IsEqual(1);
        AssertThat(customer.LeaveCount).IsEqual(1);
    }

    [TestCase]
    public void Claim_is_cleared_when_the_session_ends()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(first);
        _desk.Checkout(second);
        var cashier = new object();
        AssertThat(_desk.TryClaim(cashier)).IsTrue();
        AssertThat(_desk.Scan(0, cashier)).IsTrue();
        AssertThat(_desk.Scan(1, cashier)).IsTrue();
        AssertThat(_desk.PayCard(BasketTotal, cashier)).IsTrue();

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(_desk.TryClaim(new object())).IsTrue();
    }

    [TestCase]
    public void Unclaimed_player_flow_is_unchanged()
    {
        var raised = 0;
        _desk.PaymentReady += _ => raised++;
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        AssertThat(_desk.Scan(0)).IsTrue();
        AssertThat(raised).IsEqual(0);
        AssertThat(_desk.Scan(1)).IsTrue();
        AssertThat(raised).IsEqual(1);
        _desk.Interact();
        AssertThat(raised).IsEqual(2);
        AssertThat(_desk.PayCard(BasketTotal)).IsTrue();

        AssertThat(_money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_progression.Awards.Count).IsEqual(1);
        AssertThat(customer.LeaveCount).IsEqual(1);
    }
}
