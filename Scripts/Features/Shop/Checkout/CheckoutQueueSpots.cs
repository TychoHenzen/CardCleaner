using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>The <c>QueueSlot</c> markers under a checkout counter, where waiting customers stand.</summary>
public sealed class CheckoutQueueSpots(Node3D counter)
{
    private const string SpotPrefix = "QueueSlot";

    private Marker3D[] _spots = Array.Empty<Marker3D>();

    /// <summary>How many queue spots the counter has.</summary>
    public int Count => _spots.Length;

    /// <summary>Finds the markers and logs when there are none.</summary>
    public void Find()
    {
        _spots = CheckoutCounterLayout.MarkersNamed(counter, SpotPrefix);
        if (MarkerNames.MissingMessage(counter.Name.ToString(), SpotPrefix, _spots.Length) is { } message)
            ILog.Error(message);
    }

    /// <summary>Where spot <paramref name="spot" /> is in the world now.</summary>
    public QueueSpot PositionOf(int spot)
    {
        var position = _spots[spot].GlobalPosition;
        return new QueueSpot(position.X, position.Y, position.Z);
    }
}
