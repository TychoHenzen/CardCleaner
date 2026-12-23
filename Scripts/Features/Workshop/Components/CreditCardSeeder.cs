using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Workshop.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Workshop.Components;

/// <summary>
///     Seats the workshop's credit card in a card holder once the card spawning service is available.
///     The cabinet reads its holders, so the seated card makes that holder count as filled; the
///     slot itself locks the card when the spawned body enters its area.
/// </summary>
public partial class CreditCardSeeder : Node, IDependent
{
    private IServiceResolver? _services;

    /// <summary>The holder that receives the credit card.</summary>
    [Export]
    public DeckSlot? Slot { get; set; }

    /// <summary>Node that owns the card until the slot takes it over.</summary>
    [Export]
    public Node3D? SpawnParent { get; set; }

    /// <summary>The credit card once it has been spawned, otherwise null.</summary>
    public Node3D? Card { get; private set; }

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<ICardSpawningService>(spawner => Callable.From(() => Seed(spawner)).CallDeferred());
    }

    // The deferred call can run after the node was freed, and IsInsideTree throws on a freed node, so check first.
    internal void Seed(ICardSpawningService spawner)
    {
        if (!IsInstanceValid(this))
            return;

        var wired = Slot != null && SpawnParent != null;
        if (!CreditCardSeeding.IsDue(IsInsideTree(), Card != null, wired) || Slot == null || SpawnParent == null)
            return;

        var seat = Slot.GlobalTransform;
        seat.Origin = Slot.SeatPosition(0);
        Card = spawner.SpawnCard(CreditCardSeeding.Signature, seat, SpawnParent);
    }
}
