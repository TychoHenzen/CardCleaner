using System.Collections.Generic;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>The checkout side of a customer: the basket it hands over and how it waits in line.</summary>
public partial class Customer : IBasketLooks
{
    /// <summary>The items handed over at the counter; empty until the customer hands its basket over.</summary>
    public CheckoutBasket Basket => _visit.Basket;

    /// <summary>How the customer pays. Set by the spawner before the customer enters the tree.</summary>
    public PaymentMethod Method { get; set; } = PaymentMethod.Card;

    /// <summary>True from the moment the basket is handed over until the customer leaves or gives up.</summary>
    public bool Waiting => _visit.Waiting;

    public IReadOnlyList<StockItemLook?> TakeBasketLooks() => _shelves.TakeLooks();

    /// <summary>Walks to a point in the queue. Ignored once the customer is no longer waiting.</summary>
    public void QueueAt(QueueSpot spot) => Apply(_visit.QueueAt(spot));

    /// <summary>Ends the wait: the customer walks out. Does nothing once it has left or been freed.</summary>
    public void Leave() => Apply(_visit.Leave());

    // A counter with a place in the world is faced while handing over and waiting; a test stand-in has none.
    private void FaceCounter()
    {
        if (Handoff is Node3D counter)
            _figure?.FaceToward(counter.GlobalPosition);
    }
}
