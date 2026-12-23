using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     The engine side of the restocker: its place in the tree, the scan of the shop, its hands and the navigation
///     agent. It does what <see cref="IRestockerBrain" /> asks and decides nothing.
/// </summary>
internal sealed class RestockerWorld : IRestockerWorld
{
    private readonly Restocker _owner;
    private readonly RestockerHands _hands;
    private readonly RestockerScan _scan;
    private readonly CustomerNavigator _navigator;
    private RestockerScanResult _seen = new();
    private ShelfLevel? _putBackLevel;

    public RestockerWorld(Restocker owner, Node3D hand, NavigationAgent3D agent)
    {
        _owner = owner;
        Home = owner.GlobalPosition;
        _hands = new RestockerHands(owner, hand);
        _scan = new RestockerScan(owner.GetTree(), owner.PickupRadius);
        _navigator = new CustomerNavigator(owner, agent, () => Arrived?.Invoke(), () => Blocked?.Invoke());
    }

    public event Action? Arrived;

    public event Action? Blocked;

    public Vector3 Position => _owner.GlobalPosition;

    public Vector3 Home { get; }

    public bool Paused => _owner.GetTree().Paused;

    public bool Carrying => _hands.Carried != null;

    public int CarriedProducts => _hands.Carried is { } box ? RestockerScan.ProductsIn(box) : 0;

    public IRestockView Gather()
    {
        _seen = _scan.Gather(Position, _hands.Carried);
        return _seen;
    }

    public IReadOnlyList<FreeSlot> PeekSlots() => _scan.Gather(Position, _hands.Carried).Slots;

    public void WalkTo(Vector3 point) => _navigator.Start(point);

    public void Walk(double delta) => _navigator.Step(delta, _owner.MoveSpeed, _owner.StuckSeconds);

    public bool Take(int sourceId) => _seen.SourceNode(sourceId) is CardContainer container && _hands.Take(container);

    public bool Shelve(int slotId) => _seen.SlotNode(slotId) is ShelfLevel level && _hands.Shelve(level);

    public bool CanUnpackAt(int shelfId) => _hands.Carried != null && _seen.ShelfNode(shelfId) is CardShelf;

    public bool Unpack(int shelfId) =>
        _hands.Carried is { } box && _seen.ShelfNode(shelfId) is CardShelf shelf && shelf.TryUnpack(box);

    public Vector3? BeginPutBack()
    {
        _putBackLevel = _hands.Carried is { } box ? _seen.PutBackLevel(box, _hands.Origin, Position) : null;
        return _putBackLevel?.StandPoint;
    }

    public bool FinishPutBack()
    {
        var level = _putBackLevel;
        _putBackLevel = null;
        return level != null && GodotObject.IsInstanceValid(level) && _hands.Shelve(level);
    }

    public void SetDown()
    {
        _putBackLevel = null;
        _hands.SetDown();
    }
}
