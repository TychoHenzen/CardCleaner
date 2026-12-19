using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The sale at the checkout counter, without the counter's body: the queue of customers, the front customer's
///     session, the cashier's claim, payment and the text of the register. The counter node holds it as
///     <c>Model</c>, applies <see cref="Changed" /> to its display and layer, and lays props on the events.
/// </summary>
public interface ICheckoutDesk
{
    /// <summary>The customer at the front of the queue, or null when nobody is waiting.</summary>
    ICheckoutCustomer? Front { get; }

    /// <summary>The sale in progress for the front customer, or null when there is none.</summary>
    ICheckoutSession? Session { get; }

    /// <summary>The register the sale pays into. Without one, no payment is taken.</summary>
    IMoneyService? Money { get; set; }

    /// <summary>The shop's progression, which a payment awards XP to.</summary>
    IShopProgression? Progression { get; set; }

    /// <summary>True while the items are scanned and the player, not the cashier, takes the payment.</summary>
    bool CanInteract { get; }

    /// <summary>True while an automated operator holds the front customer's sale.</summary>
    bool IsClaimed { get; }

    /// <summary>What the register's display shows: the sale's step and the last message.</summary>
    string StatusText { get; }

    /// <summary>Raised when every item is scanned, and on each interaction while payment is awaited.</summary>
    event Action<ICheckoutSession>? PaymentReady;

    /// <summary>Raised when a session ends, whether it was paid or dropped.</summary>
    event Action? SessionEnded;

    /// <summary>Raised when <see cref="CanInteract" /> or <see cref="StatusText" /> may have changed.</summary>
    event Action? Changed;

    /// <summary>Raised when a session starts, with the items to lay on the tray and the copies of them.</summary>
    event Action<IReadOnlyList<CheckoutItem>, IReadOnlyList<IStockLook?>>? BasketLaid;

    /// <summary>Raised when a basket cannot be checked out, with the copies that no prop will take.</summary>
    event Action<IReadOnlyList<IStockLook?>>? BasketRejected;

    /// <summary>Raised when an item of the basket is scanned.</summary>
    event Action<int>? ItemScanned;

    /// <summary>Raised when a session ends and the tray is to be cleared.</summary>
    event Action? BasketCleared;

    /// <summary>Tells the desk where its queue stands: how many spots there are and where each one is.</summary>
    void SetQueueSpots(int count, Func<int, QueueSpot> positionOf);

    /// <summary>
    ///     Tells the desk how to take the copies of a customer's items, which the customer hands over once. The default
    ///     takes none.
    /// </summary>
    void SetLookSource(Func<ICheckoutCustomer, IReadOnlyList<IStockLook?>> takeLooks);

    /// <summary>Joins the queue. A customer already in line is ignored.</summary>
    void Checkout(ICheckoutCustomer customer);

    /// <summary>Lets an automated operator serve the front customer. One claim stands at a time.</summary>
    bool TryClaim(object claimant);

    /// <summary>Gives the claim back. A caller that does not hold the claim releases nothing.</summary>
    void ReleaseClaim(object claimant);

    /// <summary>Marks an item of the current basket scanned. False for an unknown, repeated or finished item.</summary>
    bool Scan(int itemId, object? claimant = null);

    /// <summary>Takes a card payment of the typed total for the front customer.</summary>
    bool PayCard(int typedTotal, object? claimant = null);

    /// <summary>Takes a cash payment with the change picked for the front customer.</summary>
    bool PayCash(IReadOnlyCollection<int> picked, object? claimant = null);

    /// <summary>The player uses the counter: a payment screen opens when one is awaited and none is held.</summary>
    void Interact();

    /// <summary>One frame: drops customers who left, keeps the queue moving and refreshes the text.</summary>
    void Tick();
}
