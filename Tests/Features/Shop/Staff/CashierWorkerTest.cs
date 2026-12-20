using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Staff;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     The wiring between the cashier worker node and its plain model (<c>CashierShiftTest</c> holds the rules): the
///     node steps the model at its counter, shows the figure only while the cashier is hired, and does nothing while
///     the tree is paused. The basket is two items priced 3 and 4 (see the rig).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CashierWorkerTest
{
    private const int PausedFrames = 5;

    private CashierWorkerRig _rig = null!;

    [BeforeTest]
    public async Task Setup() => _rig = await CashierWorkerRig.Create();

    [AfterTest]
    public void Teardown() => _rig.Free();

    [TestCase]
    public void Worker_steps_the_model_through_a_whole_sale_at_its_counter()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);

        AssertThat(_rig.StepUntil(() => customer.LeaveCount == 1)).IsTrue();

        AssertThat(_rig.Money.Balance).IsEqual(CashierWorkerRig.StartingBalance + CashierWorkerRig.BasketTotal);
        AssertThat(_rig.Counter.IsClaimed).IsFalse();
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

    [TestCase]
    public async Task Cashier_does_nothing_when_paused()
    {
        var customer = new FakeCheckoutCustomer(PaymentMethod.Card, 3, 4);
        _rig.Counter.Checkout(customer);
        var tree = _rig.Worker.GetTree();
        _rig.Worker.ProcessMode = Node.ProcessModeEnum.Inherit;
        tree.Paused = true;
        try
        {
            await BoundedWait.ProcessFrames(PausedFrames);

            AssertThat(_rig.Counter.IsClaimed).IsFalse();
            AssertThat(customer.LeaveCount).IsEqual(0);

            // Unpaused, the worker's own frame loop takes over the sale: its first frame claims it.
            tree.Paused = false;
            await BoundedWait.Expect(() => _rig.Counter.IsClaimed, "the cashier to claim the sale after the unpause");
        }
        finally
        {
            tree.Paused = false;
        }
    }
}
