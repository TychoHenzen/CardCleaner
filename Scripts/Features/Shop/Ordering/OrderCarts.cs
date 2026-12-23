namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     Builds the Stock app's cart, so a node holds it as <see cref="IOrderCart" /> and never names the class.
/// </summary>
public static class OrderCarts
{
    public static IOrderCart Create() => new OrderCart();
}
