using System.Linq;
using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The outcome of checking out a cart. Shortfall is 0 unless the refusal is
///     <see cref="CheckoutRefusal.InsufficientFunds"/>.
/// </summary>
public readonly record struct CheckoutPlan(CheckoutRefusal Refusal, int Total, int Shortfall, string? LockedId)
{
    /// <summary>
    ///     Checks the cart in a fixed order: empty cart first, then any locked line, then the balance.
    /// </summary>
    public static CheckoutPlan Evaluate(IOrderCart cart, int balance, int shopLevel)
    {
        if (cart.IsEmpty)
        {
            return new CheckoutPlan(CheckoutRefusal.EmptyCart, cart.Total, 0, null);
        }

        var locked = cart.Lines.FirstOrDefault(line => line.Entry.IsLocked(shopLevel));
        if (locked is not null)
        {
            return new CheckoutPlan(CheckoutRefusal.LockedItem, cart.Total, 0, locked.Entry.Id);
        }

        var total = cart.Total;
        if (total > balance)
        {
            return new CheckoutPlan(CheckoutRefusal.InsufficientFunds, total, total - balance, null);
        }

        return new CheckoutPlan(CheckoutRefusal.None, total, 0, null);
    }
}
