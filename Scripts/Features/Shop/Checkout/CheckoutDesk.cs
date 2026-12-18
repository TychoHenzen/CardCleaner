using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

internal sealed class CheckoutDesk(Func<string> name) : ICheckoutDesk
{
    private const string WrongTotalMessage = "Wrong total";
    private const string WrongChangeMessage = "Wrong change";
    private const string ClaimedMessage = "The cashier is serving this customer";
    private const string LeftMessage = "The customer left before paying";

    private readonly CheckoutQueue _queue = new();
    private readonly CheckoutClaim _claim = new();
    private Func<int, QueueSpot>? _spotAt;
    private int _spotCount;
    private Func<ICheckoutCustomer, IReadOnlyList<IStockLook?>> _takeLooks = _ => Array.Empty<IStockLook?>();
    private string _statusMessage = string.Empty;

    public ICheckoutCustomer? Front => _queue.Front;

    private CheckoutSession? _session;

    public ICheckoutSession? Session => _session;

    public IMoneyService? Money { get; set; }

    public IShopProgression? Progression { get; set; }

    public bool CanInteract => !IsClaimed && Session is { State: CheckoutState.AwaitingPayment };

    public bool IsClaimed => _claim.IsHeld;

    public string StatusText => CheckoutCounterText.For(Session, IsClaimed, _statusMessage);

    public event Action<ICheckoutSession>? PaymentReady;

    public event Action? SessionEnded;

    public event Action? Changed;

    public event Action<IReadOnlyList<CheckoutItem>, IReadOnlyList<IStockLook?>>? BasketLaid;

    public event Action<int>? ItemScanned;

    public event Action<IReadOnlyList<IStockLook?>>? BasketRejected;

    public event Action? BasketCleared;

    public void SetQueueSpots(int count, Func<int, QueueSpot> positionOf)
    {
        _spotCount = count;
        _spotAt = positionOf;
    }

    public void SetLookSource(Func<ICheckoutCustomer, IReadOnlyList<IStockLook?>> takeLooks) => _takeLooks = takeLooks;

    public void Checkout(ICheckoutCustomer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        if (_queue.Add(customer))
            Refresh();
    }

    public bool TryClaim(object claimant)
    {
        ArgumentNullException.ThrowIfNull(claimant);
        var claimable = _session is { ScannedCount: 0 } && Front is { Waiting: true };
        if (!claimable || !_claim.TryTake(claimant))
            return false;

        Changed?.Invoke();
        return true;
    }

    public void ReleaseClaim(object claimant)
    {
        ArgumentNullException.ThrowIfNull(claimant);
        _claim.Release(claimant);
        Changed?.Invoke();
    }

    public bool Scan(int itemId, object? claimant = null)
    {
        if (!CanOperate(claimant) || _session is not { } session || !session.Scan(itemId))
            return false;

        ItemScanned?.Invoke(itemId);
        Changed?.Invoke();
        if (session.State == CheckoutState.AwaitingPayment && !_claim.IsHeld)
            PaymentReady?.Invoke(session);

        Say(string.Empty);
        return true;
    }

    public bool PayCard(int typedTotal, object? claimant = null) =>
        TryPay(session => session.TryPayCard(typedTotal), WrongTotalMessage, claimant);

    public bool PayCash(IReadOnlyCollection<int> picked, object? claimant = null) =>
        TryPay(session => session.TryPayCash(picked), WrongChangeMessage, claimant);

    public void Interact()
    {
        // A claimed sale is the cashier's to finish; opening the payment screen would take the player's cursor.
        if (!IsClaimed && _session is { State: CheckoutState.AwaitingPayment } session)
            PaymentReady?.Invoke(session);
    }

    public void Tick()
    {
        DropDeparted();
        Refresh();
    }

    // The caller may act on the sale: nobody else holds the claim, and there is a register to act through.
    private bool CanOperate(object? claimant)
    {
        if (!ClaimAllows(claimant))
            return false;

        if (Money != null)
            return true;

        Say(CheckoutPaymentGuard.UnavailableMessage);
        return false;
    }

    private bool ClaimAllows(object? claimant)
    {
        if (!_claim.Excludes(claimant))
            return true;

        Say(ClaimedMessage);
        return false;
    }

    private bool TryPay(Func<CheckoutSession, bool> pay, string wrongMessage, object? claimant)
    {
        if (!ClaimAllows(claimant) || PayableSale() is not { } sale)
            return false;

        if (!pay(sale.Session))
        {
            Say(wrongMessage);
            return false;
        }

        var total = sale.Session.Total;
        sale.Money.Add(total);
        Progression?.AwardCheckout(total);
        sale.Customer.Leave();
        _queue.Remove(sale.Customer);
        CloseSession($"Paid {total}");
        Refresh();
        return true;
    }

    // The sale a payment would settle, or null after saying why there is none. A front customer who stopped
    // waiting forfeits the session on the way.
    private CheckoutSale? PayableSale()
    {
        var readiness = CheckoutPaymentGuard.Evaluate(Money != null, _session?.State, Front?.Waiting);
        ReportUnready(readiness);
        return readiness == PaymentReadiness.Ready ? CurrentSale() : null;
    }

    private void ReportUnready(PaymentReadiness readiness)
    {
        if (readiness == PaymentReadiness.CustomerLeft)
        {
            Tick();
            return;
        }

        if (CheckoutPaymentGuard.MessageFor(readiness) is { } message)
            Say(message);
    }

    private CheckoutSale? CurrentSale() =>
        _session is { } session && Front is { } customer && Money is { } money
            ? new CheckoutSale(session, customer, money)
            : null;

    // A front customer who stopped waiting forfeits the session; any other who stopped leaves the line.
    private void DropDeparted()
    {
        if (Front is { } front && !front.Waiting && _session != null)
            CloseSession(LeftMessage);

        _queue.RemoveDeparted();
    }

    // Gives each queued customer its spot (extras share the last one), then starts a session for the front one.
    private void Refresh()
    {
        if (_spotAt != null)
            _queue.AssignSpots(_spotCount, _spotAt);

        if (_session == null && Front is { } front)
            StartSession(front);

        Changed?.Invoke();
    }

    private void StartSession(ICheckoutCustomer customer)
    {
        var items = ItemsOf(customer);
        var looks = _takeLooks(customer);
        try
        {
            _session = new CheckoutSession(items, customer.Method);
        }
        catch (ArgumentException ex)
        {
            ILog.Warning($"{name()} sent a basket that cannot be checked out: {ex.Message}");
            BasketRejected?.Invoke(looks);
            customer.Leave();
            _queue.Remove(customer);
            Refresh();
            return;
        }

        BasketLaid?.Invoke(items, looks);
    }

    // Ends the session: its props are freed, then listeners hear it and the message is shown.
    private void CloseSession(string message)
    {
        BasketCleared?.Invoke();
        _session = null;
        _claim.Clear();
        Changed?.Invoke();
        SessionEnded?.Invoke();
        Say(message);
    }

    private void Say(string message)
    {
        _statusMessage = message;
        Changed?.Invoke();
    }

    private static List<CheckoutItem> ItemsOf(ICheckoutCustomer customer) => customer.Basket.Items
        .Select((offer, index) => new CheckoutItem(index, offer.AskingPrice))
        .ToList();
}
