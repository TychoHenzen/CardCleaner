namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Builds the entry of a payment screen. The screen holds it as <see cref="IPaymentEntry" />.</summary>
public static class PaymentEntries
{
    /// <summary>An entry with no sale open.</summary>
    public static IPaymentEntry Create() => new PaymentEntry();
}
