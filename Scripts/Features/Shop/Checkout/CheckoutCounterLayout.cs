using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Puts a checkout counter's item props on its marker spots, and finds the markers.</summary>
public static class CheckoutCounterLayout
{
    /// <summary>
    ///     Adds one prop per placement to <paramref name="counter" />, each at its item spot's marker, lifted by its
    ///     place in the stack. A counter with no item spots takes every prop at its own origin.
    /// </summary>
    public static Dictionary<int, CheckoutItemProp> AddProps(Node3D counter, Marker3D[] itemSpots,
        IReadOnlyList<TrayPlacement> placements, Action<int> onScan)
    {
        var props = new Dictionary<int, CheckoutItemProp>();
        foreach (var placement in placements)
        {
            var prop = new CheckoutItemProp
            {
                ItemId = placement.ItemId, OnScan = onScan, Look = placement.Look as StockItemLook
            };
            counter.AddChild(prop);
            var origin = placement.OnSpot ? itemSpots[placement.Spot].GlobalPosition : counter.GlobalPosition;
            prop.GlobalPosition = origin + Vector3.Up * placement.Lift;
            props[placement.ItemId] = prop;
        }

        return props;
    }

    /// <summary>The <see cref="Marker3D" /> children named <paramref name="prefix" /> and a number, in order.</summary>
    public static Marker3D[] MarkersNamed(Node parent, string prefix)
    {
        var markers = parent.GetChildren().OfType<Marker3D>().ToArray();
        var names = markers.Select(marker => marker.Name.ToString()).ToArray();
        return MarkerNames.OrderedPositions(names, prefix).Select(position => markers[position]).ToArray();
    }
}
