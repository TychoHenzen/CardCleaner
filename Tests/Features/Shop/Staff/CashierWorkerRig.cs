using System;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Staff;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>
///     A checkout counter with a hired cashier beside it, shared by the cashier suites so each only states its
///     scenario. The basket is two items priced 3 and 4, so the total is 7. The worker's own frame loop is off (its
///     process mode is disabled), so a test sets the clock by stepping <see cref="CashierWorker.Step" />. A step is
///     0.1 seconds.
/// </summary>
public sealed class CashierWorkerRig
{
    public const int StartingBalance = CheckoutCounterRig.StartingBalance;
    public const int BasketTotal = 7;
    public const double StepSeconds = 0.1;

    // 300 steps is 30 seconds: enough for a whole sale (claim, two scans, payment) with room to spare.
    private const int StepLimit = 300;

    private CashierWorkerRig()
    {
    }

    public IMoneyAccount Money { get; private init; } = null!;
    public CheckoutCounter Counter { get; private init; } = null!;
    public OpenProgression Progression { get; private init; } = null!;
    public FakeStaffService Staff { get; private init; } = null!;
    public FakeShopDayService Day { get; private init; } = null!;
    public CashierWorker Worker { get; private init; } = null!;

    public static async Task<CashierWorkerRig> Create()
    {
        var counterRig = await CheckoutCounterRig.Create();

        var staff = new FakeStaffService(StaffDefaults.Cashier());
        staff.HiredIds.Add(StaffDefaults.CashierId);
        var day = new FakeShopDayService { IsOpen = true };
        TestServices.Container.RegisterSingleton<IStaffService>(staff);
        TestServices.Container.RegisterSingleton<IShopDayService>(day);

        var worker = new CashierWorker { Counter = counterRig.Counter, ProcessMode = Node.ProcessModeEnum.Disabled };
        TestServices.Inject(worker);
        counterRig.Counter.GetParent()!.AddChild(worker);

        return new CashierWorkerRig
        {
            Money = counterRig.Money,
            Counter = counterRig.Counter,
            Progression = counterRig.Progression,
            Staff = staff,
            Day = day,
            Worker = worker,
        };
    }

    public void Free()
    {
        Counter.GetParent()?.Free();
        TestServices.Reset();
    }

    /// <summary>Steps the worker <paramref name="count" /> times.</summary>
    public void Step(int count)
    {
        for (var i = 0; i < count; i++)
            Worker.Step(StepSeconds);
    }

    /// <summary>Steps the worker until the condition holds, or returns false after <see cref="StepLimit" /> steps.
    /// </summary>
    public bool StepUntil(Func<bool> done)
    {
        for (var i = 0; i < StepLimit && !done(); i++)
            Worker.Step(StepSeconds);
        return done();
    }
}
