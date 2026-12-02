using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Staff;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     When the hired cashier takes a sale and when it leaves one alone: a closed shop, a sale the player already
///     started, a cashier not hired, a second customer in the queue, and the figure that shows the hire.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CashierWorkerClaimTest
{
    private CashierWorkerRig _rig = null!;

    [BeforeTest]
    public async Task Setup() => _rig = await CashierWorkerRig.Create();

    [AfterTest]
    public void Teardown() => _rig.Free();

    [TestCase]
    public void Cashier_waits_while_shop_closed()
    {
        _rig.Day.IsOpen = false;
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);

        _rig.Step(100);

        AssertThat(_rig.Counter.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance);
    }

    [TestCase]
    public void Cashier_skips_customer_when_player_started_session()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        AssertThat(_rig.Counter.Scan(0)).IsTrue();

        _rig.Step(100);

        AssertThat(_rig.Counter.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance);
    }

    [TestCase]
    public void Cashier_not_hired_does_nothing()
    {
        _rig.Staff.HiredIds.Clear();
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);

        _rig.Step(100);

        AssertThat(_rig.Counter.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
    }

    [TestCase]
    public void Second_customer_not_claimed_until_first_paid()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(first);
        _rig.Counter.Checkout(second);
        AssertThat(_rig.StepUntil(() => _rig.Counter.IsClaimed)).IsTrue();
        AssertThat(ReferenceEquals(_rig.Counter.Front, first)).IsTrue();

        _rig.Step(30);
        AssertThat(second.LeaveCount).IsEqual(0);

        AssertThat(_rig.StepUntil(() => first.LeaveCount == 1)).IsTrue();
        AssertThat(second.LeaveCount).IsEqual(0);
    }

    [TestCase]
    public void Figure_visible_only_while_hired()
    {
        var figure = new Node3D();
        _rig.Worker.Figure = figure;

        _rig.Staff.Dismiss(StaffDefaults.CashierId);
        AssertThat(figure.Visible).IsFalse();

        AssertThat(_rig.Staff.Hire(StaffDefaults.CashierId)).IsEqual(StaffResult.Hired);
        AssertThat(figure.Visible).IsTrue();

        figure.Free();
    }
}
