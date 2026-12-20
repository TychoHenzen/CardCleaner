using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;
using CardCleaner.Scripts.Features.Shop.Screens;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The payment screen of the checkout counter. It opens when the counter is ready for payment and shows the
///     keypad for a card customer or the change panel for a cash customer. Each attempt goes to the counter, which
///     decides it. A refused attempt clears the entry and keeps the screen open; Escape or Cancel closes it without
///     paying.
/// </summary>
public partial class CheckoutPaymentUi : CanvasLayer, IDependent, IModalScreen
{
    private const int PanelWidth = 420;
    private const int Margin = 16;
    private const string CloseAction = "ui_cancel";

    private IServiceResolver? _services;
    private ICursorOwner? _cursor;
    private PlayerController? _player;
    private CheckoutKeypadPanel _keypad = null!;
    private CheckoutChangePanel _change = null!;
    private Label _message = null!;

    /// <summary>What is typed, picked and shown; the screen copies it onto its controls.</summary>
    public IPaymentEntry Model { get; } = PaymentEntries.Create();

    [Export]
    public CheckoutCounter? Counter { get; set; }

    public CheckoutKeypadPanel Keypad => _keypad;

    public CheckoutChangePanel ChangePanel => _change;

    public Label MessageText => _message;

    public string TypedText => Model.Typed;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        Visible = false;
        BuildLayout();
        _services?.Get<ICursorOwner>(cursor => _cursor = cursor);
        if (Counter != null)
        {
            Counter.PaymentReady += Open;
            Counter.SessionEnded += Close;
        }

        Model.Changed += Apply;
        _keypad.DigitPressed += Model.AppendDigit;
        _keypad.ClearPressed += Model.ClearTyped;
        _keypad.ConfirmPressed += PayByCard;
        _change.DenominationPressed += Model.AddPick;
        _change.ClearPressed += Model.ClearPicks;
        _change.ConfirmPressed += PayByCash;
    }

    public override void _EnterTree() => AddToGroup(IModalScreen.GroupName);

    public override void _ExitTree()
    {
        // Freed while open: give the cursor and the player's control back.
        Close();
        if (Counter != null)
        {
            Counter.PaymentReady -= Open;
            Counter.SessionEnded -= Close;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CloseAction))
            return;

        GetViewport().SetInputAsHandled();
        Close();
    }

    // Shows the screen for the front customer's method. A second request while open only refreshes the entry.
    private void Open(ICheckoutSession session)
    {
        if (Counter?.Front == null)
            return;

        var wasOpen = Visible;
        Model.Open(session);
        if (wasOpen)
            return;

        Visible = true;
        _cursor?.Claim(this);
        _player = GetTree().GetFirstNodeInGroup("player") as PlayerController;
        if (_player != null)
            _player.ControlEnabled = false;
    }

    // Idempotent: paying, cancelling, the counter ending the session and the day report may each call it.
    public void Close()
    {
        if (!Visible)
            return;

        Visible = false;
        Model.Reset();
        _cursor?.Release(this);
        if (_player != null)
        {
            _player.ControlEnabled = true;
            _player = null;
        }
    }

    private void PayByCard()
    {
        if (Counter == null || !Counter.PayCard(Model.TypedAmount))
            Model.RefuseCard();
    }

    private void PayByCash()
    {
        if (Counter == null || !Counter.PayCash(Model.Picked))
            Model.RefuseCash();
    }

    // Copies the entry onto the controls: the panel in use, its readout and the message.
    private void Apply()
    {
        _keypad.Visible = Model.ShowsKeypad;
        _change.Visible = !Model.ShowsKeypad;
        _message.Text = Model.Message;
        if (Model.Readout is not { } readout)
            return;

        if (Model.ShowsKeypad)
            _keypad.ShowReadout(readout);
        else
            _change.ShowReadout(readout);
    }

    private void BuildLayout()
    {
        var column = ScreenPanel.AddTo(this, PanelWidth, Margin);
        column.AddChild(new Label { Text = "Take payment" });

        _keypad = new CheckoutKeypadPanel();
        column.AddChild(_keypad);
        _change = new CheckoutChangePanel();
        column.AddChild(_change);

        _message = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_message);

        var cancel = new Button { Text = "Cancel" };
        cancel.Pressed += Close;
        column.AddChild(cancel);
    }
}
