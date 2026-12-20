using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Restocking;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>
///     A scripted engine side for the restocker brain: what the scan finds, where things stand, what the hands
///     accept, and a log of every call the brain makes. It is its own scan result too.
/// </summary>
internal sealed class FakeRestockerWorld : IRestockerWorld, IRestockView
{
    public static readonly Vector3 SourcePoint = new(10f, 0f, 0f);
    public static readonly Vector3 SlotPoint = new(20f, 0f, 0f);
    public static readonly Vector3 ShelfPoint = new(30f, 0f, 0f);
    public static readonly Vector3 RackPoint = new(40f, 0f, 0f);

    public event Action? Arrived;

    public event Action? Blocked;

    public List<string> Calls { get; } = new();

    public List<StockSource> SourceList { get; } = new();

    public List<FreeSlot> SlotList { get; } = new();

    public Vector3 Position { get; set; }

    public Vector3 Home { get; set; }

    public bool Paused { get; set; }

    public bool Carrying { get; set; }

    public int CarriedProducts { get; set; }

    public bool TakeWorks { get; set; } = true;

    public bool ShelveWorks { get; set; } = true;

    public bool ShelfIsThere { get; set; } = true;

    public bool UnpackWorks { get; set; } = true;

    public Vector3? SlotStandPointValue { get; set; } = SlotPoint;

    public Vector3? RackStandPoint { get; set; } = RackPoint;

    public bool FinishWorks { get; set; } = true;

    public IReadOnlyList<StockSource> Sources => SourceList;

    public IReadOnlyList<FreeSlot> Slots => SlotList;

    public int Count(string call) =>
        Calls.FindAll(c => c == call || c.StartsWith(call + ":", StringComparison.Ordinal)).Count;

    public void Arrive() => Arrived?.Invoke();

    public void Block() => Blocked?.Invoke();

    /// <summary>One rack pack and one free product-shelf level that takes it.</summary>
    public void OfferOnePack()
    {
        SourceList.Add(new StockSource(0, CardCleaner.Scripts.Features.Shop.Shelves.StockKind.Pack, true, 1f, 1));
        SlotList.Add(new FreeSlot(0, 0, CardCleaner.Scripts.Features.Shop.Shelves.ShelfKind.ProductShelf));
    }

    /// <summary>One rack pack and two free product-shelf levels of the same shelf, which stand in one place.</summary>
    public void OfferOnePackAndTwoLevelsOfOneShelf()
    {
        OfferOnePack();
        SlotList.Add(new FreeSlot(1, 0, CardCleaner.Scripts.Features.Shop.Shelves.ShelfKind.ProductShelf));
    }

    public IRestockView Gather()
    {
        Calls.Add("gather");
        return this;
    }

    public IReadOnlyList<FreeSlot> PeekSlots() => SlotList;

    public float Distance(int sourceId, int slotId) => 1f;

    public Vector3? SourceStandPoint(int sourceId) => SourcePoint;

    public Vector3? SlotStandPoint(int slotId) => SlotStandPointValue;

    public Vector3? ShelfPosition(int shelfId) => ShelfPoint;

    public void WalkTo(Vector3 point) => Calls.Add($"walkto:{point.X}");

    public void Walk(double delta) => Calls.Add("walk");

    public bool Take(int sourceId)
    {
        Calls.Add("take");
        return TakeWorks;
    }

    public bool Shelve(int slotId)
    {
        Calls.Add("shelve");
        return ShelveWorks;
    }

    public bool CanUnpackAt(int shelfId) => ShelfIsThere;

    public bool Unpack(int shelfId)
    {
        Calls.Add("unpack");
        return UnpackWorks;
    }

    public Vector3? BeginPutBack()
    {
        Calls.Add("beginputback");
        return RackStandPoint;
    }

    public bool FinishPutBack()
    {
        Calls.Add("finishputback");
        return FinishWorks;
    }

    public void SetDown() => Calls.Add("setdown");
}
