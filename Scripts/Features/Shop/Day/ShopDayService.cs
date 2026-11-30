using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Customers;
using Godot;
using Saveable;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The scene's shop day node. It builds the shop day (<see cref="IShopDay" />) from its exports, registers it
///     for the scene as <see cref="IShopDayService" /> and <see cref="IComplaintLog" />, moves its clock each frame
///     and saves it.
/// </summary>
public partial class ShopDayService : Node, IServiceProvider, IDependent, ISaveable
{
    private IShopDay? _model;
    private IServiceResolver? _services;

    /// <summary>The clock face's opening minute.</summary>
    [Export]
    public float OpeningMinutes { get; set; } = IShopDay.DefaultOpeningMinutes;

    /// <summary>The clock face's closing minute.</summary>
    [Export]
    public float ClosingMinutes { get; set; } = IShopDay.DefaultClosingMinutes;

    /// <summary>Simulated seconds from opening to closing time.</summary>
    [Export]
    public float DayLengthSeconds { get; set; } = IShopDay.DefaultDayLengthSeconds;

    // ASSUMPTION (Low): built from the exports on first use, so the scene's values and a test's object initializer
    // are both set by then. Changing an export later has no effect.
    public IShopDay Model => _model ??= ShopDays.Create(OpeningMinutes, ClosingMinutes, DayLengthSeconds);

    public StringName UniqueID => "shop_day";

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        AddToGroup("service_providers");
        if (_services != null)
        {
            Model.Resolve(_services);
            return;
        }

        if (!Model.CanSettle)
            ILog.Error($"{Name} was not injected");
    }

    // Time only runs while the tree runs: a paused tree stops _Process, and with it the clock.
    public override void _Process(double delta) => Model.Tick(delta);

    public void RegisterServices(IServiceContainer container)
    {
        container.RegisterSingleton<IShopDayService>(Model);
        container.RegisterSingleton<IComplaintLog>(Model);
    }

    public void Save(NodeSave save) => Model.Save(save);

    public void Load(NodeSave save) => Model.Load(save, Name);
}
