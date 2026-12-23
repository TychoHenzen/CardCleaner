namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>Builds price dialogs, so the pricing screen holds an <see cref="IPriceDialog" /> and never names the
/// class.</summary>
public static class PriceDialogs
{
    /// <summary>A closed dialog.</summary>
    public static IPriceDialog Create() => new PriceDialog();
}
