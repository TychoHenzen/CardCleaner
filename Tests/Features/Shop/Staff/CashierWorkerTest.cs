using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     The hired cashier stepped through a whole sale; the basket is two items priced 3 and 4 (see the rig).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CashierWorkerTest
{
    private const int StartingBalance = CashierWorkerRig.StartingBalance;
    private const int BasketTotal = CashierWorkerRig.BasketTotal;

    private CashierWorkerRig _rig = null!;

    [BeforeTest]
    public async Task Setup() => _rig = await CashierWorkerRig.Create();

    [AfterTest]
    public void Teardown() => _rig.Free();

    [TestCase]
    public void Cashier_completes_card_checkout_without_input()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);

        AssertThat(_rig.StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(_rig.Money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
        AssertThat(_rig.Progression.Awards[0]).IsEqual(BasketTotal);
        AssertThat(_rig.Counter.Session).IsNull();
        AssertThat(_rig.Counter.IsClaimed).IsFalse();
    }

    [TestCase]
    public void Cashier_timings_come_from_the_staff_catalog_role()
    {
        const float Fast = 0.1f; // the StaffDefaults timings need about 80 steps; these need about 6
        _rig.Staff.Replace(StaffDefaults.Cashier() with
        {
            SecondsPerScan = Fast, SecondsPerPayment = Fast, TakeOverDelay = Fast,
        });
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);

        for (var i = 0; i < 20 && customer.LeaveCount == 0; i++)
            _rig.Worker.Step(CashierWorkerRig.StepSeconds);

        AssertThat(customer.LeaveCount).IsEqual(1);
    }

    [TestCase]
    public void Cashier_completes_cash_checkout()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Cash, 3, 4);
        _rig.Counter.Checkout(customer);

        AssertThat(_rig.StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(_rig.Money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
        AssertThat(_rig.Counter.IsClaimed).IsFalse();
    }

    [TestCase]
    public void Balance_and_XP_increase_once()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        AssertThat(_rig.StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        _rig.Step(50);

        AssertThat(_rig.Money.Balance).IsEqual(StartingBalance + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
    }

    [TestCase]
    public void Pay_called_once_per_session()
    {
        var first = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        var second = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(first);
        _rig.Counter.Checkout(second);

        AssertThat(_rig.StepUntil(() => first.LeaveCount == 1 && second.LeaveCount == 1)).IsTrue();
        _rig.Step(50);

        AssertThat(_rig.Money.Balance).IsEqual(StartingBalance + BasketTotal + BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(2);
    }
}
