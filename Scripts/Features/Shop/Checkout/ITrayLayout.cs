using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The items laid on the counter's tray, as plain numbers: which spot each takes, how high each stands in its
///     stack, and which settle when one below is bagged. The tray node turns the answers into props.
/// </summary>
public interface ITrayLayout
{
    /// <summary>Places each item on a spot, stacking those that share one.</summary>
    TrayLaid Lay(IReadOnlyList<CheckoutItem> items, IReadOnlyList<IStockLook?> looks,
        int spotCount);

    /// <summary>Bags an item, or returns null for one that is not on the tray.</summary>
    TrayScan? Scan(int itemId);

    /// <summary>Forgets every item.</summary>
    void Clear();
}
