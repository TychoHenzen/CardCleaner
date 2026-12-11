using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The shop scene with its player stood wherever a case wants them, holding cards or an ordered container, and the
///     four ways of letting go of them pressed the way the device would: Q, X, the right button (an aimed drop) and V.
///     The left click and the right button with Shift are pressed the same way, and the hand's key hints are read off
///     the hint board the scene publishes to.
/// </summary>
internal sealed class PutDownRig
{
    private const string CardScene = "res://Scenes/Components/CardShader.tscn";
    private const ulong Seed = 4242;

    // Half the 1.8 m capsule in Scenes/Components/player.tscn: the player's origin when they stand on the floor.
    private const float PlayerStandHeight = 0.9f;

    // Long enough for a player set down beside a wall or a shelf to be pushed clear of it and come to rest.
    private const int StandFrames = 20;

    // Long enough for a released body to start falling, so one that has not moved yet does not count as at rest.
    private const int FallStartFrames = 15;

    private Action? _q;
    private Action? _x;
    private Action? _v;
    private Action<MouseActionArgs>? _right;
    private Action<MouseActionArgs>? _left;
    private int _cards;

    private PutDownRig(Node3D shop)
    {
        Shop = shop;
        Player = shop.GetNode<PlayerController>("Player");
        Camera = Player.GetNode<Camera3D>("Head/Camera3D");
        Hand = Player.GetNode<IHand>("CardInteraction/Hand");
        Interaction = Player.GetNode<InteractionSystem>("Head/Camera3D/InteractionSystem");
        Dropper = Player.GetNode<CardDropper>("CardInteraction/CardDropper");
    }

    public Node3D Shop { get; }
    public PlayerController Player { get; }
    public Camera3D Camera { get; }
    public IHand Hand { get; }
    public InteractionSystem Interaction { get; }
    public CardDropper Dropper { get; }
    public ControlHintBoard Hints { get; } = new();
    public Vector3 Eye => Camera.GlobalPosition;
    public Vector3 Ahead => -Camera.GlobalBasis.Z;

    /// <summary>The shop scene, not yet in the tree, its services registered and the player's keys captured.</summary>
    public static PutDownRig Load()
    {
        var shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        var rig = new PutDownRig(shop);
        ShopSceneServices.RegisterWithCardSpawner(shop, Seed);
        TestServices.Container.RegisterSingleton<IControlHints>(rig.Hints);
        var input = ShopClickCapture.Register(click => rig._left = click, press => rig._right = press);
        input.When(x => x.RegisterAction(Arg.Any<object>(), "hand_put_down", Key.Q, Arg.Any<Action>()))
            .Do(ci => rig._q = ci.Arg<Action>());
        input.When(x => x.RegisterAction(Arg.Any<object>(), "card_drop_single", Key.X, Arg.Any<Action>()))
            .Do(ci => rig._x = ci.Arg<Action>());
        input.When(x => x.RegisterAction(Arg.Any<object>(), "card_strap", Key.V, Arg.Any<Action>()))
            .Do(ci => rig._v = ci.Arg<Action>());
        return rig;
    }

    public void PressQ() => _q!.Invoke();

    public void PressX() => _x!.Invoke();

    public void PressV() => _v!.Invoke();

    /// <summary>
    ///     Frees the shop, then waits out the frees it queued as it left the tree: the hand clears its key hints on
    ///     leaving, and the HUD, still listening, queues its old hint chips for freeing. A suite calls this last in its
    ///     teardown, or gdUnit counts those chips as orphan nodes.
    /// </summary>
    public async Task Unload()
    {
        Shop.Free();
        await BoundedWait.ForQueuedFrees();
    }

    public void PressRight(bool shift = false) => _right!.Invoke(new MouseActionArgs(true, shift));

    public void ReleaseRight(bool shift = false) => _right!.Invoke(new MouseActionArgs(false, shift));

    /// <summary>A left click, pressed and released, on whatever the player aims at.</summary>
    public void Click()
    {
        _left!.Invoke(new MouseActionArgs(true, false));
        _left.Invoke(new MouseActionArgs(false, false));
    }

    /// <summary>Stands the player on the floor at (x, z) and, once they are at rest, turns their eye to look.</summary>
    public async Task Stand(float x, float z, Func<Vector3, Vector3> lookAt)
    {
        Player.GlobalPosition = new Vector3(x, PlayerStandHeight, z);
        await BoundedWait.SyncPhysicsFrames(StandFrames);
        Camera.LookAt(lookAt(Eye));
        await BoundedWait.SyncPhysicsFrames(2);
    }

    /// <summary>Loose cards in the shop, taken into the hand in order.</summary>
    public CardController[] HoldCards(int count)
    {
        var cards = Enumerable.Range(0, count).Select(_ => MakeCard()).ToArray();
        foreach (var card in cards)
            AssertBool(Hand.TryTake(card)).IsTrue();
        return cards;
    }

    /// <summary>A container ordered on the PC, wherever it was delivered.</summary>
    public CardContainer Order(string id)
    {
        var item = Shop.GetNode<StockApp>("PcDesktopViewport/StockApp").Catalog!.Items.Single(i => i.Id == id);
        Shop.GetNode<MoneyService>("Services/MoneyService").Model.Add(item.Price);
        var result = Shop.GetNode<OrderingService>("Services/OrderingService").Order(item);
        AssertBool(result.Succeeded).IsTrue();
        return (CardContainer)result.Spawned!;
    }

    public CardBundle Deck() =>
        Shop.GetTree().GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Single(bundle => bundle.IsInsideTree());

    public static async Task ComeToRest(params RigidBody3D[] bodies)
    {
        await BoundedWait.SyncPhysicsFrames(FallStartFrames);
        await BoundedWait.Expect(() => bodies.All(body => body.Sleeping), "the released items coming to rest");
    }

    /// <summary>The box round a body's collision shapes, in world space.</summary>
    public static Aabb Bounds(Node3D body)
    {
        var points = new List<Vector3>();
        foreach (var node in body.GetChildren().OfType<CollisionShape3D>())
        {
            var bounds = node.Shape.GetDebugMesh().GetAabb();
            points.AddRange(Enumerable.Range(0, 8).Select(i => node.GlobalTransform * bounds.GetEndpoint(i)));
        }

        return points.Skip(1).Aggregate(new Aabb(points[0], Vector3.Zero), (box, point) => box.Expand(point));
    }

    private CardController MakeCard()
    {
        var card = GD.Load<PackedScene>(CardScene).Instantiate<CardController>();
        Shop.GetNode("World/Cards").AddChild(card);
        // Along the storefront floor, away from every spot a case stands at, so a waiting card is in no one's way.
        card.GlobalPosition = new Vector3(10f + 0.5f * _cards++, 0.1f, 11f);
        return card;
    }
}
