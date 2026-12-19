using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     The scannable item props a checkout counter lays out for its front customer's basket. <see cref="ITrayLayout" />
///     decides where each stands and which settle; the tray adds and moves the props.
/// </summary>
public sealed class CheckoutItemTray(Node3D counter, Action<int> onScan)
{
    private const string SpotPrefix = "ItemSpot";

    private readonly ITrayLayout _stack = TrayLayouts.Create();
    private Dictionary<int, CheckoutItemProp> _props = new();
    private Marker3D[] _spots = Array.Empty<Marker3D>();

    /// <summary>Finds the item spots under the counter. Call it once the counter's markers are children.</summary>
    public void FindSpots() => _spots = CheckoutCounterLayout.MarkersNamed(counter, SpotPrefix);

    /// <summary>Lays one prop per item; <paramref name="looks" />[i] is item i's copy. A spare copy is freed.</summary>
    public void Lay(IReadOnlyList<CheckoutItem> items, IReadOnlyList<StockItemLook?> looks)
    {
        var laid = _stack.Lay(items, looks, _spots.Length);
        _props = CheckoutCounterLayout.AddProps(counter, _spots, laid.Placements, onScan);
        foreach (var spare in laid.Spare)
            (spare as StockItemLook)?.Discard();
    }

    /// <summary>Bags an item's prop and settles the props that stood above it.</summary>
    public void MarkScanned(int itemId)
    {
        if (_stack.Scan(itemId) is not { } scan)
            return;

        foreach (var settle in scan.Settles)
            _props[settle.ItemId].SettleBy(settle.Drop);

        _props[itemId].MarkScanned();
    }

    /// <summary>Frees every prop.</summary>
    public void Clear()
    {
        foreach (var prop in _props.Values)
            prop.QueueFree();

        _props.Clear();
        _stack.Clear();
    }
}
