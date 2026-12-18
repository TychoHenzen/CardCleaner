using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Where one item goes on the tray: its item spot, and its height above the spot's marker.</summary>
public readonly record struct TrayPlacement(int ItemId, int Spot, float Lift, IStockLook? Look);

/// <summary>One prop that sinks by <paramref name="Drop" /> because the item under it was bagged.</summary>
public readonly record struct TraySettle(int ItemId, float Drop);

/// <summary>What bagging an item does to the stack: the props above it that sink.</summary>
public readonly record struct TrayScan(IReadOnlyList<TraySettle> Settles);

/// <summary>The tray's placements, and the copies that had no item to belong to and need freeing.</summary>
public readonly record struct TrayLaid(IReadOnlyList<TrayPlacement> Placements, IReadOnlyList<IStockLook> Spare);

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
