namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     What the screens and the register's text read of one customer's checkout: the total, how the customer pays and
///     how far the scanning has got. Scanning and paying go through <see cref="ICheckoutDesk" />.
/// </summary>
public interface ICheckoutSession
{
    /// <summary>The sum of the basket's asking prices.</summary>
    int Total { get; }

    /// <summary>How many items the basket holds.</summary>
    int ItemCount { get; }

    /// <summary>How the customer pays.</summary>
    PaymentMethod Method { get; }

    /// <summary>The cash the customer hands over; zero for a card payment.</summary>
    int Tendered { get; }

    /// <summary>Scanning, awaiting payment, or paid.</summary>
    CheckoutState State { get; }

    /// <summary>How many items are scanned.</summary>
    int ScannedCount { get; }

    /// <summary>The sum of the asking prices scanned so far: the register's running subtotal.</summary>
    int ScannedTotal { get; }
}
