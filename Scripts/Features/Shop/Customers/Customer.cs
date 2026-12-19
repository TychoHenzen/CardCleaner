using System;
using System.Collections.Generic;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     A shop customer. It walks its planned picks on the baked navigation mesh (through a
///     <see cref="CustomerNavigator" />), takes or refuses each one, hands its basket to the checkout through
///     <see cref="Handoff" />, waits in line, walks to the despawn point and frees itself. A customer with nothing
///     to buy walks to its browse point first and looks for <see cref="BrowseSeconds" />. Every customer that
///     leaves empty-handed says why: the price complaint of a refused pick, or "nothing in stock" when it found
///     nothing it could take. Its <see cref="Figure" /> walks and turns with it, and the customer stands still while
///     the figure picks an item up, shakes its head at a price or hands its basket over. A
///     <see cref="CustomerVisit" /> decides each step; the node walks, shows and frees as the visit asks.
/// </summary>
public partial class Customer : CharacterBody3D, ICheckoutCustomer
{
    private const float DefaultSpeed = 1.6f;
    private const float DefaultStuckSeconds = 8f;
    private const float DefaultBrowseSeconds = 2f;

    private readonly CustomerShelves _shelves = new();
    private readonly CustomerVisit _visit;
    private ICheckoutHandoff? _handoff;
    private IComplaintLog? _complaints;
    private CustomerNavigator? _navigator;
    private HumanFigure? _figure;

    public Customer()
    {
        _visit = new CustomerVisit(_shelves, () => Name.ToString());
    }

    [Export]
    public float Speed { get; set; } = DefaultSpeed;

    [Export]
    public float StuckSeconds { get; set; } = DefaultStuckSeconds;

    /// <summary>How long a customer with nothing to buy stands at its browse point before it gives up.</summary>
    [Export]
    public float BrowseSeconds { get; set; } = DefaultBrowseSeconds;

    /// <summary>Set by the spawner before the customer enters the tree.</summary>
    public ICheckoutHandoff? Handoff
    {
        get => _handoff;
        set => (_handoff, _visit.HasHandoff) = (value, value is not null);
    }

    /// <summary>Set by the spawner before the customer enters the tree.</summary>
    public IComplaintLog? Complaints
    {
        get => _complaints;
        set => (_complaints, _visit.Complaints) = (value, value);
    }

    public CustomerState State => _visit.State;

    /// <summary>How many shelf items the customer is carrying.</summary>
    public int CarriedCount => _shelves.CarriedCount;

    /// <summary>The person drawn for this customer; null in a scene without a Figure node.</summary>
    public HumanFigure? Figure => _figure;

    /// <summary>Raised once, when the visit is over for any reason (also when the node leaves the tree).</summary>
    public event Action<Customer>? Finished;

    public override void _Ready()
    {
        _navigator = new CustomerNavigator(this, GetNode<NavigationAgent3D>("Agent"), OnArrived, GiveUp);
        _figure = GetNodeOrNull<HumanFigure>("Figure");
    }

    public override void _ExitTree()
    {
        _shelves.Free();
        RaiseFinished();
    }

    /// <summary>
    ///     Starts the visit: walk the picks in order, then the counter when carrying, then the despawn point. With no
    ///     pick to visit, the customer looks at <paramref name="browse" /> first (when given), then complains and
    ///     leaves.
    /// </summary>
    public void Begin(
        IReadOnlyList<PlannedPick> plan, ShelfOfferIndex offers, Vector3 counter, Vector3 despawn, Vector3? browse)
    {
        _shelves.Use(offers);
        Apply(_visit.Begin(plan, counter, despawn, browse));
    }

    /// <summary>Ends the visit now: carried items go back to their slots, then the customer leaves.</summary>
    public void GiveUp() => Apply(_visit.GiveUp());

    public override void _PhysicsProcess(double delta)
    {
        if (_visit.Walking)
            _navigator?.Step(delta, Speed, StuckSeconds);
        else
            Apply(_visit.Tick(delta));

        _figure?.Follow(this, Velocity, delta);
    }

    private void OnArrived()
    {
        Velocity = Vector3.Zero;
        Apply(_visit.Arrived(BrowseSeconds));
    }

    // Does what the visit asks, and tells it what only the node can know until it asks for nothing more.
    private void Apply(VisitEffect effect)
    {
        while (effect.Kind != VisitEffectKind.None)
        {
            switch (effect.Kind)
            {
                case VisitEffectKind.Walk:
                    _navigator!.Start(effect.Point);
                    return;
                case VisitEffectKind.Act:
                    effect = _visit.ActStarted(Show(effect));
                    continue;
                case VisitEffectKind.FaceCounter:
                    FaceCounter();
                    return;
                case VisitEffectKind.Handoff:
                    Handoff?.Checkout(this);
                    return;
                case VisitEffectKind.Finish:
                    RaiseFinished();
                    QueueFree();
                    return;
                default:
                    return;
            }
        }
    }

    // Turns the figure and plays the clip, and returns how many seconds the clip lasts (0 when nothing played).
    private float Show(VisitEffect effect)
    {
        if (effect.Face is { } point)
            _figure?.FaceToward(point);
        if (effect.FaceCounter)
            FaceCounter();

        return effect.Clip is { } clip ? _figure?.Act(clip) ?? 0f : 0f;
    }

    private void RaiseFinished()
    {
        if (_visit.TryRaiseFinished())
            Finished?.Invoke(this);
    }
}
