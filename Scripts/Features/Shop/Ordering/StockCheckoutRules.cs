using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     What pressing Checkout on the Stock app does to a cart, and what the player is told. No engine types.
/// </summary>
public static class StockCheckoutRules
{
    /// <summary>
    ///     Checks the cart out and returns the line to show. A delivered unit leaves the cart; the first unit that is
    ///     not delivered stops the run and leaves the rest in the cart. The run is synchronous, so a second press finds
    ///     the cart already empty.
    /// </summary>
    /// <param name="cart">The cart to check out.</param>
    /// <param name="balance">The player's money, or null when there is no money service.</param>
    /// <param name="level">The shop level.</param>
    /// <param name="orderOne">
    ///     Orders one unit of the item id and says how it went, or null when no item has that id. Null itself means
    ///     there is no ordering service.
    /// </param>
    public static string Run(IOrderCart cart, int? balance, int level, Func<string, OrderStatus?>? orderOne)
    {
        if (balance is not { } funds || orderOne == null)
            return OrderingSheet.Unavailable;

        var plan = CheckoutPlan.Evaluate(cart, funds, level);
        return plan.Refusal == CheckoutRefusal.None
            ? Deliver(cart, orderOne)
            : StockOutcomeText.Refusal(plan, NameOf(cart, plan.LockedId));
    }

    private static string Deliver(IOrderCart cart, Func<string, OrderStatus?> orderOne)
    {
        var pending = cart.Lines.Select(line => (Id: line.Entry.Id, Quantity: line.Quantity)).ToList();
        var total = pending.Sum(entry => entry.Quantity);
        var delivered = 0;
        foreach (var (id, quantity) in pending)
        {
            for (var unit = 0; unit < quantity; unit++)
            {
                var status = orderOne(id) ?? OrderStatus.InvalidItem;
                if (status != OrderStatus.Success)
                    return OrderingSheet.CartStopped(delivered, total, status);
                cart.RemoveOne(id);
                delivered++;
            }
        }

        return OrderingSheet.CartDelivered;
    }

    private static string NameOf(IOrderCart cart, string? id) =>
        cart.Lines.FirstOrDefault(line => line.Entry.Id == id)?.Entry.Name ?? id ?? string.Empty;
}
