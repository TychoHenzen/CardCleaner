using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     The visit of one customer, with no node in it: it walks the planned picks, takes or refuses each one, hands
///     its basket to the checkout, waits in line and leaves. A customer with nothing to buy looks at its browse point
///     first. Every customer that leaves empty-handed says why. Each call answers with the <see cref="VisitEffect" />
///     the customer's node does next; the node reports back what it could not know, such as how long a clip lasts.
/// </summary>
internal sealed class CustomerVisit
{
    private readonly IVisitShelves _shelves;
    private readonly Func<string> _label;
    private IReadOnlyList<PlannedPick> _plan = Array.Empty<PlannedPick>();
    private Vector3 _counter;
    private Vector3 _despawn;
    private Vector3? _browse;
    private VisitWalk _walk = VisitWalk.None;
    private int _next;
    private int _visited;
    private double _pauseLeft;
    private VisitNext _after;
    private VisitNext _pending;
    private bool _complained;
    private bool _finishedRaised;

    /// <param name="shelves">The shelves and the carried stock.</param>
    /// <param name="label">Names the customer in a log line.</param>
    public CustomerVisit(IVisitShelves shelves, Func<string> label) => (_shelves, _label) = (shelves, label);

    public CustomerState State { get; private set; } = CustomerState.Entering;

    /// <summary>True while the customer walks, so the navigator steps; otherwise <see cref="Tick" /> runs.</summary>
    public bool Walking => _walk != VisitWalk.None;

    /// <summary>True from the moment the basket is handed over until the customer leaves or gives up.</summary>
    public bool Waiting => State == CustomerState.Queued && !_finishedRaised;

    /// <summary>Whether a checkout handoff is set; with none, a customer returns what it carries.</summary>
    public bool HasHandoff { get; set; }

    public IComplaintLog? Complaints { get; set; }

    /// <summary>The items handed over at the counter; empty until the customer hands its basket over.</summary>
    public CheckoutBasket Basket { get; private set; } = new(Array.Empty<ShelfOffer>());

    /// <summary>
    ///     Starts the visit: walk the picks in order, then the counter when carrying, then the despawn point. With no
    ///     pick to visit, the customer looks at <paramref name="browse" /> first (when given), then complains and
    ///     leaves.
    /// </summary>
    public VisitEffect Begin(IReadOnlyList<PlannedPick> plan, Vector3 counter, Vector3 despawn, Vector3? browse)
    {
        (_plan, _counter, _despawn, _browse) = (plan, counter, despawn, browse);
        _next = 0;
        _visited = 0;
        return WalkToNextPick();
    }

    /// <summary>Ends the visit now: carried items go back to their slots, then the customer leaves.</summary>
    public VisitEffect GiveUp()
    {
        _after = VisitNext.None;
        _shelves.ReturnToSlots();
        return State == CustomerState.Leaving ? Finish() : StartLeaving();
    }

    /// <summary>Walks to a point in the queue. Ignored once the customer is no longer waiting.</summary>
    public VisitEffect QueueAt(QueueSpot spot) =>
        Waiting ? StartWalk(VisitWalk.ToQueue, new Vector3(spot.X, spot.Y, spot.Z)) : VisitEffect.None;

    /// <summary>Ends the wait: the customer walks out. Does nothing once it has left or been freed.</summary>
    public VisitEffect Leave() => Waiting ? StartLeaving() : VisitEffect.None;

    /// <summary>One physics step while standing: counts the pause down and goes on when it ends.</summary>
    public VisitEffect Tick(double delta)
    {
        if (_after == VisitNext.None || (_pauseLeft -= delta) > 0)
            return VisitEffect.None;

        var next = _after;
        _after = VisitNext.None;
        return Run(next);
    }

    /// <summary>The walk ended at its target. <paramref name="browseSeconds" /> is how long a browser looks.</summary>
    public VisitEffect Arrived(float browseSeconds)
    {
        var walk = _walk;
        _walk = VisitWalk.None;
        switch (walk)
        {
            case VisitWalk.ToPick:
                return ArrivedAtPick();
            case VisitWalk.ToBrowse:
                _pauseLeft = browseSeconds;
                _after = VisitNext.LeaveEmptyHanded;
                return VisitEffect.None;
            case VisitWalk.ToCounter:
                return ActThen(FigureClip.HandOver, VisitNext.HandOver, null, true);
            case VisitWalk.ToQueue:
                return new VisitEffect(VisitEffectKind.FaceCounter);
            case VisitWalk.ToDespawn:
                return Finish();
            default:
                return VisitEffect.None;
        }
    }

    /// <summary>
    ///     The figure played an <see cref="VisitEffectKind.Act" /> that lasts <paramref name="seconds" /> (0 when it
    ///     played nothing). The customer stands that long, then goes on; with no time to wait it goes on at once.
    /// </summary>
    public VisitEffect ActStarted(float seconds)
    {
        var next = _pending;
        _pending = VisitNext.None;
        if (seconds <= 0f)
            return Run(next);

        _pauseLeft = seconds;
        _after = next;
        return VisitEffect.None;
    }

    /// <summary>Marks the visit over. True the first time only, so Finished is raised once.</summary>
    public bool TryRaiseFinished()
    {
        if (_finishedRaised)
            return false;

        _finishedRaised = true;
        return true;
    }

    private VisitEffect Run(VisitNext next) => next switch
    {
        VisitNext.NextPick => WalkToNextPick(),
        VisitNext.LeaveEmptyHanded => LeaveEmptyHanded(),
        VisitNext.StartLeaving => StartLeaving(),
        VisitNext.HandOver => HandOverBasket(),
        _ => VisitEffect.None,
    };

    // Stands still for the figure's action, then goes on; with no action to show (none given, or none the figure can
    // play) it goes on at once.
    private VisitEffect ActThen(FigureClip? clip, VisitNext next, Vector3? face = null, bool faceCounter = false)
    {
        if (clip is null && face is null && !faceCounter)
            return Run(next);

        _pending = next;
        return VisitEffect.Act(clip, face, faceCounter);
    }

    private VisitEffect StartWalk(VisitWalk walk, Vector3 target)
    {
        _walk = walk;
        return VisitEffect.Walk(target);
    }

    private VisitEffect StartLeaving()
    {
        State = CustomerState.Leaving;
        return StartWalk(VisitWalk.ToDespawn, _despawn);
    }

    private VisitEffect WalkToNextPick()
    {
        while (_next < _plan.Count)
        {
            if (_shelves.ApproachPointFor(_plan[_next].Offer.OfferId) is { } approach)
            {
                State = _visited == 0 ? CustomerState.Entering : CustomerState.Browsing;
                return StartWalk(VisitWalk.ToPick, approach);
            }

            _next++;
        }

        if (_shelves.CarriedCount > 0)
        {
            State = CustomerState.ToCounter;
            return StartWalk(VisitWalk.ToCounter, _counter);
        }

        if (_visited != 0 || _browse is not { } browse)
            return LeaveEmptyHanded();

        _browse = null;
        State = CustomerState.Browsing;
        return StartWalk(VisitWalk.ToBrowse, browse);
    }

    private VisitEffect LeaveEmptyHanded()
    {
        if (_complained)
            return StartLeaving();

        Complain(RefusalReason.NothingInStock);
        return ActThen(FigureClip.Refuse, VisitNext.StartLeaving);
    }

    private void Complain(RefusalReason reason)
    {
        _complained = true;
        Complaints?.Add(RefusalText.For(reason));
    }

    // The figure shows what happened at the slot before the customer walks on; with nothing to show, it walks on.
    private VisitEffect ArrivedAtPick()
    {
        _visited++;
        var shown = TryPick(_plan[_next]);
        _next++;
        return ActThen(shown.Clip, VisitNext.NextPick, shown.Face);
    }

    // A level whose stock is gone is skipped with no purchase; the customer complains only if it ends up with nothing.
    // Returns what the figure shows at the level: picking the item up, or refusing its price, facing the level.
    private PickShown TryPick(PlannedPick pick)
    {
        if (_shelves.StockedLevelAt(pick.Offer.OfferId) is not { } level)
            return new PickShown(null, null);

        if (!pick.Outcome.Buys)
        {
            Complain(pick.Outcome.Reason ?? RefusalReason.PriceTooHigh);
            return new PickShown(FigureClip.Refuse, level);
        }

        return new PickShown(_shelves.TryTake(pick.Offer) ? FigureClip.PickUp : null, level);
    }

    private VisitEffect HandOverBasket()
    {
        if (!HasHandoff)
        {
            ILog.Error($"{_label()} has no checkout handoff; it returns what it carries.");
            _shelves.ReturnToSlots();
            return StartLeaving();
        }

        Basket = new CheckoutBasket(_shelves.HandOver());
        State = CustomerState.Queued;
        return new VisitEffect(VisitEffectKind.Handoff);
    }

    private VisitEffect Finish()
    {
        _walk = VisitWalk.None;
        _after = VisitNext.None;
        return new VisitEffect(VisitEffectKind.Finish);
    }
}
