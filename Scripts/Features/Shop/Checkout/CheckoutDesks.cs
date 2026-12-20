using System;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Builds the desk of a checkout counter. The counter node holds it as <see cref="ICheckoutDesk" />.</summary>
public static class CheckoutDesks
{
    /// <summary>An empty desk. <paramref name="name" /> names the counter in log lines.</summary>
    public static ICheckoutDesk Create(Func<string> name) => new CheckoutDesk(name);
}
