using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Customers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Customers;

/// <summary>
///     The shelves a <see cref="CustomerVisit" /> test stands at: levels by offer id, and what is carried.
/// </summary>
internal sealed class FakeShelves : IVisitShelves
{
    private readonly List<ShelfOffer> _carried = new();

    public Dictionary<string, Vector3> Approach { get; } = new();

    public Dictionary<string, Vector3> Stocked { get; } = new();

    public bool Takes { get; set; } = true;

    public int Returned { get; private set; }

    public int CarriedCount => _carried.Count;

    public Vector3? ApproachPointFor(string offerId) => Approach.TryGetValue(offerId, out var point) ? point : null;

    public Vector3? StockedLevelAt(string offerId) => Stocked.TryGetValue(offerId, out var point) ? point : null;

    public bool TryTake(ShelfOffer offer)
    {
        if (Takes)
            _carried.Add(offer);

        return Takes;
    }

    public void ReturnToSlots()
    {
        Returned++;
        _carried.Clear();
    }

    public IReadOnlyList<ShelfOffer> HandOver()
    {
        var offers = _carried.ToList();
        _carried.Clear();
        return offers;
    }

    /// <summary>A level at <paramref name="at" /> with stock, reached from <paramref name="stand" />.</summary>
    public FakeShelves Level(string offerId, Vector3 stand, Vector3 at)
    {
        Approach[offerId] = stand;
        Stocked[offerId] = at;
        return this;
    }
}
