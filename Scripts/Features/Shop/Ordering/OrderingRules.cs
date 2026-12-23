namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>Which orders are refused before anything is built or charged. No engine types.</summary>
public static class OrderingRules
{
    /// <summary>
    ///     The reason an order is refused, or null when the delivery may be tried. A locked item is refused before a
    ///     delivery point is looked at, and no progression service means every item is locked.
    /// </summary>
    /// <param name="hasScene">Whether the item names a scene to spawn.</param>
    /// <param name="price">The item's price.</param>
    /// <param name="unlocked">Whether the item is unlocked, or null when there is no progression service.</param>
    /// <param name="hasDeliveryPoint">Whether a delivery area was named or a default exists.</param>
    /// <param name="hasParent">Whether there is a node to add the spawned item to.</param>
    /// <param name="hasMoney">Whether there is a money service.</param>
    public static OrderStatus? Refusal(
        bool hasScene, int price, bool? unlocked, bool hasDeliveryPoint, bool hasParent, bool hasMoney)
    {
        if (!hasScene || price <= 0)
            return OrderStatus.InvalidItem;
        if (unlocked != true)
            return OrderStatus.Locked;
        return hasDeliveryPoint && hasParent && hasMoney ? null : OrderStatus.NoDeliveryPoint;
    }

    public static string Rejected(string id, OrderStatus status) => $"Order rejected: {id} ({status})";

    public static string Succeeded(string id, int price, int balance) =>
        $"Order succeeded: {id} for {price}, balance now {balance}";
}
