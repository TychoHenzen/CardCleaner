using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.People;
using CardCleaner.Scripts.Features.Shop.Staff;
using CardCleaner.Tests.Features.Shop.Checkout;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     The hired cashier's work over a plain checkout desk: it claims the front sale, scans, takes the payment, and
///     leaves a sale alone when the shop is closed, the cashier is not hired or the player started it. The basket is
///     two items priced 3 and 4, so the total is 7. A step is 0.1 seconds.
/// </summary>
[TestSuite]
public class CashierShiftTest
{
    private const int BasketTotal = 7;
    private const double StepSeconds = 0.1;

    // 300 steps is 30 seconds: enough for a whole sale (claim, two scans, payment) with room to spare.
    private const int StepLimit = 300;

    private CheckoutDeskRig _rig = null!;
    private ICheckoutDesk _desk = null!;
    private ICashierShift _shift = null!;
    private FakeStaffService _staff = null!;
    private FakeShopDayService _day = null!;

    [BeforeTest]
    public void Setup()
    {
        _rig = new CheckoutDeskRig();
        _desk = _rig.Desk;
        _staff = new FakeStaffService(StaffDefaults.Cashier());
        _staff.HiredIds.Add(StaffDefaults.CashierId);
        _day = new FakeShopDayService { IsOpen = true };
        _shift = CashierShifts.Create();
        _shift.Staff = _staff;
        _shift.Day = _day;
    }

    [TestCase]
    public void Cashier_completes_card_checkout_without_input()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        AssertThat(StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
        AssertThat(_rig.Progression.Awards[0]).IsEqual(BasketTotal);
        AssertThat(_desk.Session).IsNull();
        AssertThat(_desk.IsClaimed).IsFalse();
    }

    [TestCase]
    public void Cashier_timings_come_from_the_staff_catalog_role()
    {
        const float Fast = 0.1f; // the StaffDefaults timings need about 80 steps; these need about 6
        _staff.Replace(StaffDefaults.Cashier() with
        {
            SecondsPerScan = Fast, SecondsPerPayment = Fast, TakeOverDelay = Fast,
        });
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        for (var i = 0; i < 20 && customer.LeaveCount == 0; i++)
            _shift.Advance(StepSeconds, _desk);

        AssertThat(customer.LeaveCount).IsEqual(1);
    }

    [TestCase]
    public void Cashier_completes_cash_checkout()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4);
        _desk.Checkout(customer);

        AssertThat(StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
        AssertThat(_desk.IsClaimed).IsFalse();
    }

    [TestCase]
    public void Balance_and_XP_increase_once()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        AssertThat(StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        Step(50);

        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
    }

    [TestCase]
    public void Pay_called_once_per_session()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(first);
        _desk.Checkout(second);

        AssertThat(StepUntil(() => first.LeaveCount == 1 && second.LeaveCount == 1)).IsTrue();
        Step(50);

        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance + BasketTotal + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(2);
    }

    [TestCase]
    public void Cashier_waits_while_shop_closed()
    {
        _day.IsOpen = false;
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        Step(100);

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance);
    }

    [TestCase]
    public void Cashier_skips_customer_when_player_started_session()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        AssertThat(_desk.Scan(0)).IsTrue();

        Step(100);

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance);
    }

    [TestCase]
    public void Cashier_not_hired_does_nothing()
    {
        _staff.HiredIds.Clear();
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        Step(100);

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_shift.Hired).IsFalse();
    }

    [TestCase]
    public void Second_customer_not_claimed_until_first_paid()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(first);
        _desk.Checkout(second);
        AssertThat(StepUntil(() => _desk.IsClaimed)).IsTrue();
        AssertThat(ReferenceEquals(_desk.Front, first)).IsTrue();

        Step(30);
        AssertThat(second.LeaveCount).IsEqual(0);

        AssertThat(StepUntil(() => first.LeaveCount == 1)).IsTrue();
        AssertThat(second.LeaveCount).IsEqual(0);
    }

    [TestCase]
    public void Cashier_finishes_claimed_customer_after_dismiss()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        AssertThat(StepUntil(() => _desk.IsClaimed)).IsTrue();

        _staff.Dismiss(StaffDefaults.CashierId);

        AssertThat(StepUntil(() => customer.LeaveCount == 1)).IsTrue();
        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
    }

    [TestCase]
    public void Customer_that_leaves_mid_flow_resets_without_paying()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        AssertThat(StepUntil(() => _desk.IsClaimed)).IsTrue();

        customer.Leave();
        Step(100);

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void Day_close_mid_claim_releases_cleanly()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);
        AssertThat(StepUntil(() => _desk.Session?.ScannedCount == 1)).IsTrue();

        _day.IsOpen = false;
        Step(1);
        AssertThat(_desk.IsClaimed).IsFalse();

        // ASSUMPTION (Low): a reopened shop does not resume a half-scanned sale; the player finishes it.
        _day.OpenShop();
        Step(100);

        AssertThat(_desk.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CheckoutDeskRig.StartingBalance);
    }

    [TestCase]
    public void Each_scan_and_the_payment_ask_the_figure_to_act_first()
    {
        var clips = new List<FigureClip>();
        _shift.Acted += clips.Add;
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _desk.Checkout(customer);

        AssertThat(StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(clips).IsEqual(new List<FigureClip> { FigureClip.PickUp, FigureClip.PickUp, FigureClip.HandOver });
    }

    [TestCase]
    public void Hired_follows_the_staff_service()
    {
        AssertThat(_shift.Hired).IsTrue();

        _staff.Dismiss(StaffDefaults.CashierId);
        AssertThat(_shift.Hired).IsFalse();

        _shift.Staff = null;
        AssertThat(_shift.Hired).IsFalse();
    }

    private void Step(int count)
    {
        for (var i = 0; i < count; i++)
            _shift.Advance(StepSeconds, _desk);
    }

    private bool StepUntil(System.Func<bool> done)
    {
        for (var i = 0; i < StepLimit && !done(); i++)
            _shift.Advance(StepSeconds, _desk);
        return done();
    }
}
