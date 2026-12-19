using System;
using Godot;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>The rules of <see cref="IRestockerBrain" />: when to scan, what to fetch, and what to do on a failure.</summary>
internal sealed class RestockerBrain : IRestockerBrain
{
    private const float HomeMeters = 0.6f;

    private readonly RestockerJob _job = new();
    private IRestockerWorld? _world;
    private IRestockView? _seen;
    private double _sinceScan;
    private bool _homing;
    private bool _puttingBack;

    public IRestockerWorld? World
    {
        get => _world;
        set
        {
            if (_world != null)
            {
                _world.Arrived -= OnArrived;
                _world.Blocked -= OnBlocked;
            }

            _world = value;
            if (_world != null)
            {
                _world.Arrived += OnArrived;
                _world.Blocked += OnBlocked;
            }
        }
    }

    public IStaffService? Staff { get; set; }

    public IShopDayService? Day { get; set; }

    public float ScanSeconds { get; set; } = 0.5f;

    public int BoxUnpackThreshold { get; set; } = 8;

    public RestockerPhase Phase => _job.Phase;

    public bool Hired => Staff?.IsHired(StaffRoleIds.Restocker) ?? false;

    private bool Active => Hired && Day is { IsOpen: true } && _world is { Paused: false };

    public void Advance(double delta)
    {
        _job.Tick(delta);
        if (_world is not { } world || !Active)
            return;

        if (_job.Phase == RestockerPhase.Idle && !_puttingBack)
        {
            _sinceScan += delta;
            if (_sinceScan >= ScanSeconds)
            {
                _sinceScan = 0;
                PlanNext(world);
            }
        }

        if (_job.Phase != RestockerPhase.Idle || _homing || _puttingBack)
            world.Walk(delta);
    }

    public void StandDown()
    {
        _world?.SetDown();
        _puttingBack = false;
        _homing = false;
        _job.Cancel();
    }

    private void PlanNext(IRestockerWorld world)
    {
        var seen = world.Gather();
        _seen = seen;
        var step = RestockPlanner.Plan(
            seen.Sources, seen.Slots, _job.BlockedPairs, seen.Distance, BoxUnpackThreshold, _job.UnreachableShelves);
        if (step.Kind == RestockStepKind.Idle || seen.SourceStandPoint(step.SourceId) is not { } source)
        {
            // Nothing can use what is in the hands (a box below the threshold, no free slot): put it back.
            if (!world.Carrying)
                GoHome(world);
            else
                PutBack(world);
            return;
        }

        _homing = false;
        _job.Begin(step);
        world.WalkTo(source);
    }

    // Walks the carried container to the rack level it came from, or another that takes it. With no rack level free
    // it is set down on the floor, unfrozen, where the next scan finds it as a loose source.
    private void PutBack(IRestockerWorld world)
    {
        if (world.BeginPutBack() is not { } stand)
        {
            world.SetDown();
            return;
        }

        _puttingBack = true;
        world.WalkTo(stand);
    }

    private void FinishPutBack(IRestockerWorld world)
    {
        _puttingBack = false;
        if (!world.FinishPutBack())
            world.SetDown();
    }

    private void GoHome(IRestockerWorld world)
    {
        if (_homing || FlatDistance(world.Position, world.Home) <= HomeMeters)
            return;

        _homing = true;
        world.WalkTo(world.Home);
    }

    private void OnArrived()
    {
        if (_world is not { } world)
            return;

        switch (_job.Phase)
        {
            case RestockerPhase.ToSource:
                ArriveAtSource(world);
                break;
            case RestockerPhase.ToShelf:
                ArriveAtShelf(world);
                break;
            default:
                _homing = false;
                if (_puttingBack)
                    FinishPutBack(world);
                break;
        }
    }

    private void OnBlocked()
    {
        if (_world is not { } world)
            return;

        if (_job.Phase != RestockerPhase.Idle)
        {
            _job.NoPath();
            return;
        }

        _homing = false;
        if (_puttingBack)
            FinishPutBack(world);
    }

    private void ArriveAtSource(IRestockerWorld world)
    {
        var step = _job.Current;
        if (!world.Take(step.SourceId) || TargetPoint(step) is not { } target)
        {
            _job.TargetLost();
            return;
        }

        _job.Arrived();
        world.WalkTo(target);
    }

    private void ArriveAtShelf(IRestockerWorld world)
    {
        var step = _job.Current;
        var done = step.Kind == RestockStepKind.UnpackBox ? Unpack(world, step) : world.Shelve(step.TargetId);
        if (done)
            _job.Arrived();
        else
            _job.TargetLost();
    }

    // Where the stock goes: in front of the level for a move, the shelf for an unpack.
    private Vector3? TargetPoint(RestockStep step) => step.Kind == RestockStepKind.UnpackBox
        ? _seen?.ShelfPosition(step.TargetId)
        : _seen?.SlotStandPoint(step.TargetId);

    // The box stays in the hands: its booster boxes and boosters move straight onto the shelf's levels, and the next
    // scan puts the box back on a rack (or unpacks it at another shelf while it still holds products). Levels may have
    // been stocked on the walk, so the threshold is checked again, on free seats as the planner counts them.
    private bool Unpack(IRestockerWorld world, RestockStep step)
    {
        if (!world.CanUnpackAt(step.TargetId))
            return false;

        var seats = RestockPlanner.SeatsForBoxContents(world.PeekSlots());
        return seats >= RestockPlanner.FreeSlotsToUnpack(BoxUnpackThreshold, world.CarriedProducts)
               && world.Unpack(step.TargetId);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
