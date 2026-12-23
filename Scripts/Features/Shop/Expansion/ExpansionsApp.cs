using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>
///     The Expansions app on the backoffice PC. It lists the storefront lots in purchase order with their price, rent,
///     extra customers and state, and offers Buy on the next lot. <see cref="IShopExpansion.TryBuy" /> decides every
///     purchase; this class only shows its outcome as a message line.
/// </summary>
public partial class ExpansionsApp : Control, IDependent
{
    private const string MessageName = "Message";

    private IServiceResolver? _services;
    private IShopExpansion? _expansion;
    private IMoneyService? _money;
    private IShopProgression? _progression;
    private VBoxContainer _lots = null!;
    private Label _message = null!;
    private bool _layoutBuilt;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        Visible = false;
        EnsureLayout();
        VisibilityChanged += Refresh;

        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IShopExpansion>(expansion =>
        {
            _expansion = expansion;
            Subscribe();
            Refresh();
        });
        _services.Get<IMoneyService>(money =>
        {
            _money = money;
            Subscribe();
            Refresh();
        });
        _services.Get<IShopProgression>(progression =>
        {
            _progression = progression;
            Subscribe();
            Refresh();
        });
    }

    // _Ready runs once, but the app can leave and re-enter the tree, so its subscriptions are restored
    // on every entry and dropped on every exit.
    public override void _EnterTree() => Subscribe();

    public override void _ExitTree() => Unsubscribe();

    private void Subscribe()
    {
        if (!IsInsideTree())
            return;

        Unsubscribe();
        if (_expansion != null)
            _expansion.Opened += OnLotOpened;
        if (_money != null)
            _money.BalanceChanged += OnBalanceChanged;
        if (_progression != null)
            _progression.ProgressChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (_expansion != null)
            _expansion.Opened -= OnLotOpened;
        if (_money != null)
            _money.BalanceChanged -= OnBalanceChanged;
        if (_progression != null)
            _progression.ProgressChanged -= Refresh;
    }

    private void OnLotOpened(string lotId) => Refresh();

    private void OnBalanceChanged(int balance) => Refresh();

    // Rebuilds the lot cards from the service's plan. The message line is left alone, so the outcome of a
    // purchase stays visible after the purchase raises its events.
    private void Refresh()
    {
        EnsureLayout();
        // Free() detaches and frees at once, so no detached card waits for a frame as an orphan. Buy runs deferred
        // (see CardFor), so a card is never freed inside its own button's Pressed signal.
        foreach (var child in _lots.GetChildren())
            child.Free();

        if (_expansion?.Plan is not { } plan)
            return;

        foreach (var row in ExpansionsSheet.Rows(plan, _progression))
            _lots.AddChild(CardFor(row));
    }

    private PanelContainer CardFor(ExpansionRow row)
    {
        var card = new PanelContainer();
        var column = new VBoxContainer();
        card.AddChild(column);
        foreach (var line in row.Lines)
            column.AddChild(new Label { Text = line });

        if (row.CanBuy)
        {
            var buy = new Button { Text = "Buy" };
            buy.Pressed += () => Callable.From(() => Buy(row.Lot)).CallDeferred();
            column.AddChild(buy);
        }

        return card;
    }

    private void Buy(ExpansionLot lot)
    {
        if (_expansion == null)
        {
            _message.Text = ExpansionsSheet.Unavailable;
            return;
        }

        var outcome = _expansion.TryBuy(lot.Id);
        _message.Text = ExpansionsSheet.MessageFor(outcome, lot, _progression?.RequiredLevel(lot.UnlockId));
    }

    private void EnsureLayout()
    {
        if (_layoutBuilt)
            return;
        _layoutBuilt = true;

        var column = new VBoxContainer();
        column.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(column);
        column.AddChild(new Label { Text = "Expansions" });
        _lots = new VBoxContainer();
        column.AddChild(_lots);
        _message = new Label { Name = MessageName };
        column.AddChild(_message);
    }
}
