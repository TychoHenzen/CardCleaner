using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Utilities;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     The player's hand router: the one place that answers what a left click on an item does
///     (<see cref="IClickRouter" />, plans in <see cref="HandClickPlans" />), the right button on the front item (with
///     Shift and an empty hand, on an aimed pile: it picks the pile up whole), and the hand's key hints. The choices
///     are <see cref="HandRouterRules" />'.
///     Nothing is clicked while a booster opens in the hand or a card drop is being aimed.
/// </summary>
public partial class CardHighlighter : Node3D, IDependent, IClickRouter
{
    private IInputService _inputService = null!;
    private IControlHints? _hints;
    private IServiceResolver? _services;
    [Export] public InteractionSystem InteractionSystem = null!;
    [Export] public CardDropper CardDropper = null!;
    [Export] public DropPreview Preview = null!;

    /// <summary>The player's hand; Godot cannot export an interface, so the node is read through IHand.</summary>
    [Export] public Node3D HandNode = null!;

    private IHand? _hand;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        if (NodeExports.ExportCheck(CardDropper, nameof(CardDropper), this) ||
            NodeExports.ExportCheck(Preview, nameof(Preview), this) ||
            NodeExports.ExportCheck(InteractionSystem, nameof(InteractionSystem), this) ||
            NodeExports.ExportCheck(HandNode, nameof(HandNode), this))
            return;

        if (HandNode is not IHand hand)
        {
            ILog.Error($"{nameof(HandNode)} of {Name} is not a hand");
            return;
        }

        var camera = InteractionSystem.Camera;
        if (camera == null)
        {
            ILog.Error("Camera not found");
            return;
        }

        hand.SetReferences(camera);
        _hand = hand;
        CardDropper.Initialize(hand, Preview);

        // The right button uses the front item (see OnRightPress).
        _services.Get<IInputService>(input =>
        {
            _inputService = input;
            _inputService.RegisterAction(this, "card_drop_prepare", MouseButton.Right, OnRightPress);
        });

        _services.Get<IControlHints>(hints => _hints = hints);

        InteractionSystem.Router = this;
        SetupCardCollisionLayers();
    }

    public override void _ExitTree()
    {
        _inputService?.UnregisterAllActions(this);
        _hints?.Clear(this);
        if (IsInstanceValid(InteractionSystem) && InteractionSystem.Router == this)
            InteractionSystem.Router = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CardDropper.IsPreparingDrop) CardDropper.UpdateDropPreview();

        // The board drops repeated identical hints, so publishing every frame costs one comparison.
        if (_hints == null || _hand is not { } hand)
            return;

        if (HandRouterRules.Hints(hand.IsOpening, () => HintState(hand)) is { } hints)
            _hints.Publish(this, hints);
        else
            _hints.Clear(this);
    }

    private HandHintState HintState(IHand hand)
    {
        var front = hand.Front as CardContainer;
        var shiftTakes = HandClickPlans.ShiftTakes(hand, InteractionSystem.Target, InteractionSystem.AimPoint);
        return new HandHintState(front?.Kind, hand.Count, hand.Cards.Count, CardDropper.IsPreparingDrop,
            front?.IsLidOpen ?? false, front?.Remaining ?? 0, hand.FrontBoosterFits)
        {
            ShiftTakesMany = HandRouterRules.TakesMany(shiftTakes),
            HoldsPile = HandClickPlans.CarriesPile(hand),
            ShiftRightTakesPile = HandClickPlans.WholePile(hand, InteractionSystem.Target) != null
        };
    }

    public bool Claims(IInteractable target) => HandClickPlans.Claims(target);

    public ClickPlan? PlanFor(IInteractable target, Vector3 point, bool shift) =>
        ClickingHand() is { } hand ? HandClickPlans.For(hand, target, point, shift) : null;

    public ClickPlan? PlanForNothing() => ClickingHand() is { } hand ? HandClickPlans.ForNothing(hand) : null;

    // The hand when a click may move something (HandRouterRules.CanClick).
    private IHand? ClickingHand() =>
        _hand is { } hand && HandRouterRules.CanClick(hand.IsOpening, CardDropper.IsPreparingDrop) ? hand : null;

    // What the button does is HandRouterRules.RightPress's choice.
    private void OnRightPress(MouseActionArgs args)
    {
        if (_hand is not { } hand)
            return;

        CardBundle? pile = null;
        var action = HandRouterRules.RightPress(args.Pressed, hand.IsOpening,
            () => args.Shift && (pile = HandClickPlans.WholePile(hand, InteractionSystem.Target)) != null,
            () => hand.Front is CardContainer);
        switch (action)
        {
            case RightButton.CompleteDrop:
                CardDropper.CompleteDropPreparation();
                break;
            case RightButton.TakePile:
                hand.TryTake(pile!);
                break;
            case RightButton.UseFront:
                hand.UseFront();
                break;
            case RightButton.AimDrop:
                CardDropper.StartDropPreparation();
                break;
        }
    }

    private void SetupCardCollisionLayers()
    {
        var cards = GetTree().GetNodesInGroup("Cards");
        foreach (var node in cards)
        {
            var card = (RigidBody3D)node;
            card.CollisionLayer = _hand!.CardCollisionLayer; // Layer 2
        }
    }
}
