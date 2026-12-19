using System;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The hired cashier's work as plain state. While the shop is open and the cashier is hired, it claims the front
///     waiting customer at the desk, scans each item and takes the payment, one <see cref="CashierPlan" /> action at a
///     time. The claim keeps the player out of that sale. A customer who leaves, or a shop that closes, ends it. The
///     <c>CashierWorker</c> node holds it, builds it with <see cref="CashierShifts" /> and forwards each frame.
/// </summary>
public interface ICashierShift
{
    /// <summary>The staff that say whether the cashier is hired and what its timings are.</summary>
    IStaffService? Staff { get; set; }

    /// <summary>Says whether the shop is open.</summary>
    IShopDayService? Day { get; set; }

    /// <summary>True while the cashier role is hired.</summary>
    bool Hired { get; }

    /// <summary>True while the cashier holds the claim on a sale.</summary>
    bool Serving { get; }

    /// <summary>Raised before the cashier scans an item or takes a payment, for its figure to play.</summary>
    event Action<FigureClip>? Acted;

    /// <summary>Advances the cashier by <paramref name="delta" /> seconds at <paramref name="desk" />.</summary>
    void Advance(double delta, ICheckoutDesk desk);
}
