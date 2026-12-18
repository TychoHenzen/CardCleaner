namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     The lines the ordering terminal and the Stock app show, as the player reads them. Plain values only.
/// </summary>
public static class OrderingSheet
{
    /// <summary>The line shown when an order is pressed while no ordering or money service is there.</summary>
    public const string Unavailable = "Ordering is unavailable right now.";

    /// <summary>The line the Stock app shows in place of the cards while there is nothing to order.</summary>
    public const string NothingToOrder = "Nothing to order.";

    /// <summary>The line the Stock app shows once every cart item was delivered.</summary>
    public const string CartDelivered = "Ordered. Items are at the delivery point.";

    public static string Balance(int balance) => $"Balance: {balance}";

    /// <summary>The label of a terminal item row.</summary>
    public static string ItemRow(string name, int price) => $"{name}  -  {price}";

    /// <summary>What the terminal says after an order was tried for the item called <paramref name="name" />.</summary>
    public static string TerminalOutcome(OrderStatus status, string name) => status switch
    {
        OrderStatus.Success => $"Ordered {name}. It is at the delivery point.",
        OrderStatus.InsufficientFunds => $"Not enough money for {name}.",
        OrderStatus.DeliveryFull => "The delivery area is full. There is no room left for another item.",
        OrderStatus.Locked => $"{name} is locked. Reach a higher shop level to order it.",
        _ => $"{name} cannot be ordered right now."
    };

    /// <summary>The price line of a Stock card.</summary>
    public static string CardPrice(int price) => $"${price}";

    /// <summary>The letter on a Stock card that has no thumbnail: the first of the name, or a question mark.</summary>
    public static string CardInitial(string? name) =>
        string.IsNullOrEmpty(name) ? "?" : name[..1].ToUpperInvariant();

    /// <summary>
    ///     The text of a Stock card button that cannot add: the level that unlocks the item, or Unavailable.
    /// </summary>
    public static string LockLabel(int? requiredLevel) =>
        requiredLevel is { } level ? $"Level {level}" : "Unavailable";

    /// <summary>The text of the cart row of a line.</summary>
    public static string CartRow(string name, int quantity) => $"{name} x{quantity}";

    public static string CartTotal(int total) => $"Total: {total}";

    /// <summary>How the Stock app tells the player some of the cart was not delivered.</summary>
    public static string CartStopped(int delivered, int total, OrderStatus status) =>
        $"Delivered {delivered} of {total}. {StockOutcomeText.Reason(status)}";
}
