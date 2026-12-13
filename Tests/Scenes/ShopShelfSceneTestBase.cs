using System;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.Features.Packs;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

// Shared setup for the suites that click on shelves in the shop scene with the interaction ray running for real from
// the camera: the shop, its player, hand and shelves, a card waiting away from the shelves, the left click the
// interaction system registers, and the helpers that aim at a seat and build stock.
[RequireGodotRuntime]
public abstract class ShopShelfSceneTestBase
{
    protected const string CardScene = "res://Scenes/Components/CardShader.tscn";
    protected const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    protected const ulong Seed = 4242;
    protected const float StandingDistance = 1.2f;

    // The card table's places.
    protected const int CardTablePlaces = 8;

    // Where a player stops in front of a shelf in play: far enough back that the aim at the slot comes in low.
    protected const float StepBackDistance = 1.8f;

    // InteractionSystem raycasts once per 0.05 s of physics time, so the aim has to outlast one interval.
    protected const int AimFrames = 6;

    // Half the 1.8 m capsule in Scenes/Components/player.tscn: the body stands on the floor.
    protected const float PlayerStandHeight = 0.9f;

    protected Node3D _shop = null!;
    protected PlayerController _player = null!;
    protected InteractionSystem _interaction = null!;
    protected IHand _hand = null!;
    protected CardShelf _cardShelf = null!;
    protected CardShelf _productShelf = null!;
    protected CardController _card = null!;
    protected Action<MouseActionArgs>? _leftClick;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        _player = _shop.GetNode<PlayerController>("Player");
        _interaction = _player.GetNode<InteractionSystem>("Head/Camera3D/InteractionSystem");
        _hand = _player.GetNode<IHand>("CardInteraction/Hand");
        _cardShelf = _shop.GetNode<CardShelf>("World/Furniture/CardShelf/Content");
        _productShelf = _shop.GetNode<CardShelf>("World/Furniture/ProductShelf/Content");

        // The test scene is not the current scene, so the scene-owned services are handed over directly, before the
        // shop enters the tree. The level targets find the hand through its group.
        ShopSceneServices.RegisterWithCardSpawner(_shop, Seed);

        var input = Substitute.For<IInputService>();
        TestServices.Container.RegisterSingleton(input);
        input.When(x => x.RegisterAction(
                Arg.Any<object>(), "interact", MouseButton.Left, Arg.Any<Action<MouseActionArgs>>()))
            .Do(ci => _leftClick = ci.Arg<Action<MouseActionArgs>>());

        // The card joins the Cards group in its _Ready, before the player's CardHighlighter readies (World precedes
        // Player in the shop), so the highlighter puts it on the card layer, where the aim finds it, and a stocked card
        // can be picked up again.
        _card = GD.Load<PackedScene>(CardScene).Instantiate<CardController>();
        _card.Position = new Vector3(-30f, 5f, -30f);
        _shop.GetNode<Node3D>("World").AddChild(_card);

        AddNode(_shop);
        await BoundedWait.SyncPhysicsFrames(AimFrames);
    }

    [AfterTest]
    public static void Teardown()
    {
        TestServices.Reset();
    }

    /// <summary>A seat and the click target that covers it.</summary>
    protected readonly record struct AimedSeat(ShelfLevelTarget Target, DeckSlot Seat);

    // The click target that covers the named seat (its place's on the card table, its level's elsewhere), and the seat.
    protected static AimedSeat TargetOf(CardShelf shelf, string seatName)
    {
        var seat = shelf.Slots.Single(slot => slot.Name == seatName);
        return new AimedSeat(shelf.TargetOf(seat)!, seat);
    }

    // Stands the player StandingDistance in front of the body (shelves face their local -Z) and turns the camera
    // onto it, so the interaction ray reaches it the way a player's aim does.
    protected async Task AimAt(Node3D body)
    {
        var standing = body.GlobalPosition + ShelfFront(body) * StandingDistance;
        _player.GlobalPosition = new Vector3(standing.X, PlayerStandHeight, standing.Z);
        _player.Rotation = Vector3.Zero;
        _interaction.Camera!.LookAt(body.GlobalPosition);
        await BoundedWait.SyncPhysicsFrames(AimFrames);
    }

    // A slot is turned to hold its card (a card table's place a half turn, so the card's top edge points away from
    // the front), so the side a player stands on is the front of the shelf the body belongs to: the shelf's -Z,
    // flattened.
    protected static Vector3 ShelfFront(Node body)
    {
        var node = body;
        while (node is not CardShelf && node.GetParent() is { } parent)
            node = parent;
        var front = -((Node3D)node).GlobalBasis.Z;
        return new Vector3(front.X, 0f, front.Z).Normalized();
    }

    protected CardController NewCard(int index)
    {
        var card = GD.Load<PackedScene>(CardScene).Instantiate<CardController>();
        card.Position = new Vector3(-30f + index, 5f, -34f);
        _shop.GetNode<Node3D>("World").AddChild(card);
        return card;
    }

    protected CardContainer NewBooster()
    {
        var booster = GD.Load<PackedScene>(BoosterScene).Instantiate<CardContainer>();
        booster.ContentSeed = Seed;
        booster.Spawning = new RecordingCardSpawner();
        booster.Position = new Vector3(-30f, 5f, -32f);
        _shop.GetNode<Node3D>("World").AddChild(booster);
        return booster;
    }

    protected static string Describe(IInteractable? target) =>
        target is Node node ? node.Name.ToString() : "nothing";
}
