using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using Saveable;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The scene's money node. It builds the money balance (<see cref="IMoneyAccount" />) from its export,
///     registers it for the scene as <see cref="IMoneyService" /> and saves it.
/// </summary>
public partial class MoneyService : Node, IServiceProvider, ISaveable
{
    private IMoneyAccount? _model;

    [Export]
    public int StartingBalance { get; set; } = IMoneyAccount.DefaultStartingBalance;

    // ASSUMPTION (Low): built from the export on first use, so the scene's value and a test's object initializer are
    // both set by then. Changing the export later has no effect.
    public IMoneyAccount Model => _model ??= MoneyAccounts.Create(StartingBalance);

    public StringName UniqueID => "money";

    public override void _Ready() => AddToGroup("service_providers");

    public void RegisterServices(IServiceContainer container) => container.RegisterSingleton<IMoneyService>(Model);

    public void Save(NodeSave save) => Model.Save(save);

    public void Load(NodeSave save) => Model.Load(save);
}
