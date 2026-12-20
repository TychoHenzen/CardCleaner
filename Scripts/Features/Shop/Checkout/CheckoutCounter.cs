using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;
using CardCleaner.Scripts.Features.Signage;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The checkout counter. Customers queue in front of it and hand over their baskets. The front customer's
///     items are laid on the counter, the player scans each one, then takes payment by card or cash. Payment adds
///     the basket total to <see cref="IMoneyService" /> once and awards shop XP for it once, then the next customer
///     comes forward. The sale itself is <see cref="Model" />; the node lays the props, shows the register's text and
///     sits on the interaction layer while a payment is awaited.
/// </summary>
[Service(typeof(ICheckoutHandoff))]
public partial class CheckoutCounter : StaticBody3D, IInteractable, IDependent, ICheckoutHandoff
{
    private const float DefaultInteractionRange = 4.5f;
    private const uint InteractableLayerBit = 4; // Layer 3, in the InteractionSystem mask

    private readonly CheckoutItemTray _tray;
    private readonly CheckoutQueueSpots _queueSpots;
    private IServiceResolver? _services;

    /// <summary>
    ///     The register's display, which shows the sale as a till does (<see cref="CheckoutCounterText" />).
    /// </summary>
    [Export]
    public SignBoard? Display { get; set; }

    [Export]
    public Node3D? HighlightMesh { get; set; }

    [Export]
    public float InteractionRange { get; set; } = DefaultInteractionRange;

    /// <summary>The sale at this counter: its queue, session, claim and payment.</summary>
    public ICheckoutDesk Model { get; }

    /// <summary>The customer at the front of the queue, or null when nobody is waiting.</summary>
    public ICheckoutCustomer? Front => Model.Front;

    /// <summary>The sale in progress for the front customer, or null when there is none.</summary>
    public ICheckoutSession? Session => Model.Session;

    /// <summary>Raised when every item is scanned, and on each interaction while payment is awaited.</summary>
    public event Action<ICheckoutSession>? PaymentReady
    {
        add => Model.PaymentReady += value;
        remove => Model.PaymentReady -= value;
    }

    /// <summary>Raised when a session ends, whether it was paid or dropped.</summary>
    public event Action? SessionEnded
    {
        add => Model.SessionEnded += value;
        remove => Model.SessionEnded -= value;
    }

    /// <summary>Injected at startup through the service resolver; assignable directly in tests.</summary>
    public IMoneyService? Money
    {
        get => Model.Money;
        set => Model.Money = value;
    }

    /// <summary>Injected at startup through the service resolver; assignable directly in tests.</summary>
    public IShopProgression? Progression
    {
        get => Model.Progression;
        set => Model.Progression = value;
    }

    /// <summary>
    ///     True while the front customer's items are scanned and the player, not the cashier, takes the payment. Only
    ///     then is the counter on the interaction layer, so otherwise the aim passes through to what lies on it.
    /// </summary>
    public bool CanInteract => Model.CanInteract;

    /// <summary>True while an automated operator holds the front customer's sale.</summary>
    public bool IsClaimed => Model.IsClaimed;

    public Node3D InteractionBody => this;

    public string Prompt => "Take payment";

    public void Inject(IServiceResolver services) => _services = services;

    public CheckoutCounter()
    {
        Model = CheckoutDesks.Create(() => Name.ToString());
        _tray = new CheckoutItemTray(this, itemId => Model.Scan(itemId));
        _queueSpots = new CheckoutQueueSpots(this);
        Model.SetLookSource(TakeLooks);
        Model.Changed += Apply;
        Model.BasketLaid += LayBasket;
        Model.BasketRejected += DiscardLooks;
        Model.ItemScanned += _tray.MarkScanned;
        Model.BasketCleared += _tray.Clear;
    }

    public override void _Ready()
    {
        ClearHighlight();
        _queueSpots.Find();
        Model.SetQueueSpots(_queueSpots.Count, _queueSpots.PositionOf);
        _tray.FindSpots();
        ResolveServices();
        Apply();
    }

    public override void _Process(double delta) => Model.Tick();

    /// <summary>Joins the queue. A customer already in line is ignored.</summary>
    public void Checkout(ICheckoutCustomer customer) => Model.Checkout(customer);

    /// <summary>Lets an automated operator (the cashier) serve the front customer.</summary>
    public bool TryClaim(object claimant) => Model.TryClaim(claimant);

    /// <summary>Gives the claim back. A caller that does not hold the claim releases nothing.</summary>
    public void ReleaseClaim(object claimant) => Model.ReleaseClaim(claimant);

    /// <summary>Marks an item of the current basket scanned. False for an unknown, repeated or finished item.</summary>
    public bool Scan(int itemId, object? claimant = null) => Model.Scan(itemId, claimant);

    /// <summary>Takes a card payment of the typed total for the front customer.</summary>
    public bool PayCard(int typedTotal, object? claimant = null) => Model.PayCard(typedTotal, claimant);

    /// <summary>Takes a cash payment with the change picked for the front customer.</summary>
    public bool PayCash(IReadOnlyCollection<int> picked, object? claimant = null) => Model.PayCash(picked, claimant);

    public void Interact() => Model.Interact();

    public void Highlight()
    {
        if (HighlightMesh != null)
            HighlightMesh.Visible = true;
    }

    public void ClearHighlight()
    {
        if (HighlightMesh != null)
            HighlightMesh.Visible = false;
    }

    // A customer that kept copies of its items hands them over once; any other has none.
    private static IReadOnlyList<IStockLook?> TakeLooks(ICheckoutCustomer customer) =>
        (customer as IBasketLooks)?.TakeBasketLooks() ?? Array.Empty<StockItemLook?>();

    // The desk offers the copies as plain looks; the props adopt the engine looks the customer captured.
    private void LayBasket(IReadOnlyList<CheckoutItem> items, IReadOnlyList<IStockLook?> looks) =>
        _tray.Lay(items, looks.Select(look => look as StockItemLook).ToList());

    private static void DiscardLooks(IReadOnlyList<IStockLook?> looks)
    {
        foreach (var look in looks)
            (look as StockItemLook)?.Discard();
    }

    private void ResolveServices()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IMoneyService>(money => Money = money);
        _services.Get<IShopProgression>(progression => Progression ??= progression);
    }

    // Puts the counter on the interaction layer exactly while CanInteract holds, and the sale's step and the last
    // message on the register display. Every change of the sale calls it at once, so an aim in the same frame sees
    // it; the display skips a text it already shows.
    private void Apply()
    {
        var layer = Model.CanInteract ? CollisionLayer | InteractableLayerBit : CollisionLayer & ~InteractableLayerBit;
        if (layer != CollisionLayer)
            CollisionLayer = layer;

        if (Display != null)
            Display.Text = Model.StatusText;
    }
}
