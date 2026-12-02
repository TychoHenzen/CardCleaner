using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     How the hired cashier lets go of a claimed sale: it finishes a customer after being dismissed, it resets
///     without paying when the customer leaves mid-flow, and it releases cleanly when the shop day closes.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CashierWorkerReleaseTest
{
    private CashierWorkerRig _rig = null!;

    [BeforeTest]
    public async Task Setup() => _rig = await CashierWorkerRig.Create();

    [AfterTest]
    public void Teardown() => _rig.Free();

    [TestCase]
    public void Cashier_finishes_claimed_customer_after_dismiss()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        AssertThat(_rig.StepUntil(() => _rig.Counter.IsClaimed)).IsTrue();

        _rig.Staff.Dismiss(StaffDefaults.CashierId);

        AssertThat(_rig.StepUntil(() => customer.LeaveCount == 1)).IsTrue();
        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance + CashierWorkerRig.BasketTotal);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(1);
    }

    [TestCase]
    public void Customer_that_leaves_mid_flow_resets_without_paying()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        AssertThat(_rig.StepUntil(() => _rig.Counter.IsClaimed)).IsTrue();

        customer.Leave();
        _rig.Step(100);

        AssertThat(_rig.Counter.IsClaimed).IsFalse();
        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance);
        AssertThat(_rig.Progression.Awards.Count).IsEqual(0);
    }

    [TestCase]
    public void Day_close_mid_claim_releases_cleanly()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        AssertThat(_rig.StepUntil(() => _rig.Counter.Session?.ScannedCount == 1)).IsTrue();

        _rig.Day.IsOpen = false;
        _rig.Step(1);
        AssertThat(_rig.Counter.IsClaimed).IsFalse();

        // ASSUMPTION (Low): a reopened shop does not resume a half-scanned sale; the player finishes it.
        _rig.Day.OpenShop();
        _rig.Step(100);

        AssertThat(_rig.Counter.IsClaimed).IsFalse();
        AssertThat(customer.LeaveCount).IsEqual(0);
        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance);
    }
}
