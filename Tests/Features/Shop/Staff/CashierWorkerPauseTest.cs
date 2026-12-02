using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     The hired cashier does nothing while the game is paused. This is the one cashier suite that turns the worker's
///     own frame loop on, so it waits on process frames and polls for the claim instead of counting physics frames.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CashierWorkerPauseTest
{
    private const int PausedFrames = 5;

    private CashierWorkerRig _rig = null!;

    [BeforeTest]
    public async Task Setup() => _rig = await CashierWorkerRig.Create();

    [AfterTest]
    public void Teardown() => _rig.Free();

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
