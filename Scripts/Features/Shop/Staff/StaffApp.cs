using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The Staff app on the backoffice PC. It lists each staff role with its hire fee, daily wage and unlock state,
///     and offers Hire, or Dismiss once the role is hired. Its <see cref="Model" /> decides every card and message;
///     this class only draws them.
/// </summary>
public partial class StaffApp : Control, IDependent
{
    private const string MessageName = "Message";

    private IServiceResolver? _services;
    private VBoxContainer _roles = null!;
    private Label _message = null!;
    private bool _layoutBuilt;

    public StaffApp()
    {
        Model = StaffScreens.App();
        Model.Changed += ShowCards;
        Model.MessageChanged += ShowMessage;
    }

    /// <summary>The cards, the message line and the services behind them.</summary>
    public IStaffAppPresenter Model { get; }

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        Visible = false;
        EnsureLayout();
        VisibilityChanged += Model.Refresh;

        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        Model.Resolve(_services);
    }

    // _Ready runs once, but the app can leave and re-enter the tree, so its subscriptions are restored
    // on every entry and dropped on every exit.
    public override void _EnterTree() => Model.Attach();

    public override void _ExitTree() => Model.Detach();

    // Rebuilds the role cards. The message line is left alone, so the outcome of a hire or dismissal stays visible
    // after the change raises its events.
    private void ShowCards()
    {
        EnsureLayout();
        // Free() detaches and frees at once. Hire and Dismiss run deferred (see CardFor), so a card is never
        // freed inside its own button's Pressed signal.
        foreach (var child in _roles.GetChildren())
            child.Free();

        foreach (var card in Model.Cards)
            _roles.AddChild(CardFor(card));
    }

    private void ShowMessage()
    {
        EnsureLayout();
        _message.Text = Model.Message;
    }

    private PanelContainer CardFor(StaffCard card)
    {
        var panel = new PanelContainer();
        var column = new VBoxContainer();
        panel.AddChild(column);
        column.AddChild(new Label { Text = card.Name });
        column.AddChild(new Label { Text = card.FeeText });
        column.AddChild(new Label { Text = card.WageText });
        if (card.LockText is { } lockText)
            column.AddChild(new Label { Text = lockText });

        if (card.Hired)
        {
            var dismiss = new Button { Name = "Dismiss", Text = "Dismiss" };
            dismiss.Pressed += () => Callable.From(() => Model.Dismiss(card)).CallDeferred();
            column.AddChild(dismiss);
        }
        else
        {
            var hire = new Button { Name = "Hire", Text = "Hire", Disabled = !card.CanHire };
            hire.Pressed += () => Callable.From(() => Model.Hire(card)).CallDeferred();
            column.AddChild(hire);
        }

        return panel;
    }

    private void EnsureLayout()
    {
        if (_layoutBuilt)
            return;
        _layoutBuilt = true;

        var column = new VBoxContainer();
        column.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(column);
        column.AddChild(new Label { Text = "Staff" });
        _roles = new VBoxContainer();
        column.AddChild(_roles);
        _message = new Label { Name = MessageName };
        column.AddChild(_message);
    }
}
