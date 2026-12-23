using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The hired cashier. Its <see cref="Model" /> claims the front waiting customer at the counter, scans each item
///     and takes the payment by itself; this node resolves the services, steps the model each frame and shows the
///     cashier's figure while the cashier is hired, which also picks up each item it scans and hands the sale over
///     when it takes the payment.
/// </summary>
public partial class CashierWorker : Node, IDependent
{
    private IServiceResolver? _services;

    public CashierWorker()
    {
        Model = CashierShifts.Create();
        Model.Acted += clip => (Figure as HumanFigure)?.Act(clip);
    }

    /// <summary>The checkout counter the cashier works.</summary>
    [Export]
    public CheckoutCounter? Counter { get; set; }

    /// <summary>
    ///     The cashier's figure behind the counter. Shown only while the cashier is hired; a <see cref="HumanFigure" />
    ///     also picks up each item it scans and hands the sale over when it takes the payment.
    /// </summary>
    [Export]
    public Node3D? Figure { get; set; }

    /// <summary>The cashier's work: the claim, the plan and the payment.</summary>
    public ICashierShift Model { get; }

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IStaffService>(staff =>
        {
            Model.Staff = staff;
            staff.Changed += RefreshFigure;
            RefreshFigure();
        });
        _services.Get<IShopDayService>(day => Model.Day = day);
    }

    public override void _ExitTree()
    {
        if (Model.Staff != null)
            Model.Staff.Changed -= RefreshFigure;
    }

    public override void _Process(double delta) => Step(delta);

    /// <summary>Advances the cashier by one frame. Public so tests can drive it without a frame loop.</summary>
    public void Step(double delta)
    {
        if (Counter is { } counter)
            Model.Advance(delta, counter.Model);
    }

    private void RefreshFigure()
    {
        if (Figure != null)
            Figure.Visible = Model.Hired;
    }
}
