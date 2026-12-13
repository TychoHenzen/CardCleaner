using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.Features.Packs;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     A click on free space on the card table puts the hand's front card into the place the player aims at, and a
///     click on a card takes that card and no other, leaving the cards in the other places where they are (#691). A
///     click on free space on a product shelf stocks the level's next free seat, and a click on its stock takes the
///     level's last item. The interaction ray runs for real from the camera aimed at the seat, and a level refuses
///     stock its shelf kind does not take. Items move as records, so the stocked card is a new body with the same
///     signature.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopShelfStockSceneTest
{
    private const string CardScene = "res://Scenes/Components/CardShader.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private const ulong Seed = 4242;
    private const float StandingDistance = 1.2f;

    // The card table's places, and how far from flat a card on it may lie (the issue's bound).
    private const int CardTablePlaces = 8;
    private const float MaxCardTiltDegrees = 15f;

    // Where a player stops in front of a shelf in play: far enough back that the aim at the slot comes in low.
    private const float StepBackDistance = 1.8f;

    // InteractionSystem raycasts once per 0.05 s of physics time, so the aim has to outlast one interval.
    private const int AimFrames = 6;

    // Half the 1.8 m capsule in Scenes/Components/player.tscn: the body stands on the floor.
    private const float PlayerStandHeight = 0.9f;

    private Node3D _shop = null!;
    private PlayerController _player = null!;
    private InteractionSystem _interaction = null!;
    private IHand _hand = null!;
    private CardShelf _cardShelf = null!;
    private CardShelf _productShelf = null!;
    private CardController _card = null!;
    private Action<MouseActionArgs>? _leftClick;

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

    [TestCase]
    public void EveryLevelOfAProductShelfHasOneClickTarget()
    {
        var covered = _productShelf.LevelTargets.Select(target => target.Level).ToArray();
        var levels = _productShelf.Levels.Count();
        AssertThat(covered.Length).IsEqual(levels);
        AssertThat(covered.Distinct().Count()).IsEqual(levels);
        AssertBool(_productShelf.LevelTargets.Any(target => target.Place != null)).IsFalse();
    }

    // The card table is one level of eight places, and each place is a click target of its own (#691).
    [TestCase]
    public void EveryPlaceOfTheCardTableHasItsOwnClickTarget()
    {
        var places = _cardShelf.Slots.ToArray();
        var covered = _cardShelf.LevelTargets.Select(target => target.Seat).ToArray();

        AssertThat(places.Length).IsEqual(CardTablePlaces);
        AssertThat(covered.Length).IsEqual(CardTablePlaces);
        AssertBool(places.All(place => covered.Contains(place))).IsTrue();
        AssertBool(places.All(place => _cardShelf.TargetOf(place)?.Seat == place)).IsTrue();
    }

    [TestCase]
    public async Task AClickOnAFreeCardSeatStocksTheFrontCardInHand()
    {
        var signature = _card.Signature;
        AssertBool(_hand.TryTake(_card)).IsTrue();
        var (target, seat) = TargetOf(_cardShelf, "Slot1");

        await AimAt(seat);
        AssertBool(ReferenceEquals(_interaction.Target, target))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected {target.Name}")
            .IsTrue();
        AssertThat(_interaction.Prompt).IsEqual("Put the card here");
        _leftClick!.Invoke(new MouseActionArgs(true, false));

        AssertInt(target.Level!.Count).IsEqual(1);
        AssertThat(((CardController)seat.Cards.Single()).Signature).IsEqual(signature);
        AssertInt(_hand.Count).IsEqual(0);
        AssertThat(target.CollisionLayer).IsEqual(4u);
        await BoundedWait.ForQueuedFrees();
    }

    // E4 (#691): the card table is empty and the player holds a card, aims at the empty place 3 and clicks. The card
    // lies in place 3, and places 1 and 2 stay empty.
    [TestCase]
    public async Task E4_ACardClickedOntoPlace3LiesInPlace3()
    {
        AssertBool(_hand.TryTake(_card)).IsTrue();
        var (target, third) = TargetOf(_cardShelf, "Slot3");

        await AimAt(third);
        AssertBool(ReferenceEquals(_interaction.Target, target))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected {target.Name}")
            .IsTrue();
        AssertThat(_interaction.Prompt).IsEqual("Put the card here");
        _leftClick!.Invoke(new MouseActionArgs(true, false));

        var places = target.Level!.Seats;
        AssertBool(places[2].HasCards).IsTrue();
        AssertBool(places[0].HasCards || places[1].HasCards).IsFalse();
        AssertThat(target.Level.Count).IsEqual(1);
        AssertInt(_hand.Count).IsEqual(0);
        await BoundedWait.ForQueuedFrees();
    }

    // E1 (#691): four cards lie in places 1 to 4 of the row. The player, with an empty hand, aims at the card in place
    // 2 and clicks. The hand holds that card, and the cards of places 1, 3 and 4 are still on the table.
    [TestCase]
    public async Task E1_ClickingTheCardInPlace2PicksUpThatCard()
    {
        var places = StockRowOfFourCards();

        await AimAt(places[1]);
        _leftClick!.Invoke(new MouseActionArgs(true, false));
        await BoundedWait.SyncPhysicsFrames(AimFrames);

        AssertInt(_hand.Count).IsEqual(1);
        AssertThat(((CardController)_hand.Front!).Signature).IsEqual(RowSignatures[1]);
        AssertBool(places[0].HasCards && places[2].HasCards && places[3].HasCards).IsTrue();
        AssertThat(CardIn(places[0])).IsEqual(RowSignatures[0]);
        AssertThat(CardIn(places[2])).IsEqual(RowSignatures[2]);
        AssertThat(CardIn(places[3])).IsEqual(RowSignatures[3]);
        await BoundedWait.ForQueuedFrees();
    }

    // E3 (#691): after the pick-up of E1, the cards of places 3 and 4 stay in places 3 and 4 and place 2 stays empty.
    // The cards must not slide over once the frames after the click have run.
    [TestCase]
    public async Task E3_TheOtherCardsStayInTheirPlacesAfterAPickUp()
    {
        var places = StockRowOfFourCards();

        await AimAt(places[1]);
        _leftClick!.Invoke(new MouseActionArgs(true, false));
        await BoundedWait.SyncPhysicsFrames(AimFrames);

        AssertBool(places[1].HasCards).IsFalse();
        AssertThat(CardIn(places[2])).IsEqual(RowSignatures[2]);
        AssertThat(CardIn(places[3])).IsEqual(RowSignatures[3]);
        AssertThat(places[0].Cards.Count + places[2].Cards.Count + places[3].Cards.Count).IsEqual(3);
        AssertThat(_cardShelf.Levels.First().Count).IsEqual(3);
        await BoundedWait.ForQueuedFrees();
    }

    // E2 (#691): the aim highlight covers the place the player aims at and no other, and the prompt names the card in
    // that place. Aimed at place 3, the highlight and the prompt move to the card in place 3.
    [TestCase]
    public async Task E2_OnlyTheAimedPlaceIsHighlightedAndNamed()
    {
        var places = StockRowOfFourCards();

        await AimAt(places[1]);
        AssertBool(HighlightedPlaces(_cardShelf).SequenceEqual([places[1]]))
            .OverrideFailureMessage($"highlighted: {Names(HighlightedPlaces(_cardShelf))}").IsTrue();
        AssertThat(_interaction.Prompt).IsEqual("Pick up Rare special card");

        await AimAt(places[2]);
        AssertBool(HighlightedPlaces(_cardShelf).SequenceEqual([places[2]]))
            .OverrideFailureMessage($"highlighted: {Names(HighlightedPlaces(_cardShelf))}").IsTrue();
        AssertThat(_interaction.Prompt).IsEqual("Pick up Epic special card");
    }

    // The player aims at an empty place with an empty hand: nothing is there to click, so nothing is marked.
    [TestCase]
    public async Task AnEmptyPlaceWithAnEmptyHandIsNotAimedAt()
    {
        var places = StockRowOfFourCards();

        await AimAt(places[5]);

        AssertBool(HighlightedPlaces(_cardShelf).Any()).IsFalse();
        AssertThat(_interaction.Prompt).IsEqual(string.Empty);
    }

    // The request is about a single click: Shift keeps taking as many cards as the hand has room for, last put on
    // first, from a stocked place (the issue's third design decision).
    [TestCase]
    public async Task AShiftClickOnAStockedPlaceStillTakesAsManyCardsAsFit()
    {
        var places = StockRowOfFourCards();
        var expected = Math.Min(_hand.Room, RowSignatures.Length);
        var level = _cardShelf.Levels.First();

        await AimAt(places[1]);
        _leftClick!.Invoke(new MouseActionArgs(true, true));
        await BoundedWait.SyncPhysicsFrames(AimFrames);

        AssertInt(_hand.Count).IsEqual(expected);
        AssertInt(level.Count).IsEqual(RowSignatures.Length - expected);
        AssertBool(places.Take(RowSignatures.Length - expected).All(place => place.HasCards)).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    // Shift on an empty place takes nothing, so a Shift-click never pulls a card out of a place other than the aimed
    // one.
    [TestCase]
    public async Task AShiftClickOnAnEmptyPlaceTakesNothing()
    {
        var places = StockRowOfFourCards();
        var target = _cardShelf.TargetOf(places[5])!;

        await AimAt(places[5]);

        var point = places[5].SeatPosition(0);
        AssertBool(RouterClicks.ClickAt(_interaction.Router!, target, point, shift: true)).IsFalse();
        AssertInt(_hand.Count).IsEqual(0);
        AssertThat(_cardShelf.Levels.First().Count).IsEqual(RowSignatures.Length);
    }

    // E2 of the card table (#683): the player puts eight cards on the card table one click at a time, each aimed at
    // the place it goes into. Each card lies in the place aimed at, face up on the table top, its top edge pointing
    // away from the table's front.
    [TestCase]
    public async Task E2_EightClicksLayEightCardsFaceUpOnTheCardTable()
    {
        var cards = Enumerable.Range(1, CardTablePlaces - 1).Select(NewCard).Prepend(_card).ToList();
        await BoundedWait.SyncPhysicsFrames(1);
        foreach (var card in cards)
            AssertBool(_hand.TryTake(card)).IsTrue();
        var places = _cardShelf.Levels.First().Seats;
        var target = _cardShelf.TargetOf(places[0])!;
        AssertInt(places.Count).IsEqual(CardTablePlaces);

        for (var put = 0; put < CardTablePlaces; put++)
        {
            await AimAt(places[put]);
            AssertThat(_interaction.Prompt).IsEqual("Put the card here");
            _leftClick!.Invoke(new MouseActionArgs(true, false));

            var place = places[put];
            AssertBool(place.HasCards && target.Level.Count == put + 1)
                .OverrideFailureMessage($"click {put + 1} did not put its card into {place.Name}").IsTrue();
            var (top, centre, face) = CardFacePoints.In(_cardShelf, place.Cards.Single());
            var tilt = Mathf.RadToDeg(face.AngleTo(Vector3.Up));
            var topEdge = Mathf.RadToDeg((top - centre).AngleTo(Vector3.Back));
            AssertBool(tilt <= MaxCardTiltDegrees && topEdge <= MaxCardTiltDegrees)
                .OverrideFailureMessage($"{place.Name}: the face is {tilt:0} degrees from up and the top edge "
                                        + $"{topEdge:0} degrees off pointing away from the front").IsTrue();
        }

        AssertInt(_hand.Count).IsEqual(0);
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task AimingAtTheSeatFromAStepBackFindsTheLevelTarget()
    {
        AssertBool(_hand.TryTake(_card)).IsTrue();
        var (target, seat) = TargetOf(_cardShelf, "Slot1");
        var standing = seat.GlobalPosition + ShelfFront(seat) * StepBackDistance;
        _player.GlobalPosition = new Vector3(standing.X, PlayerStandHeight, standing.Z);
        _player.Rotation = Vector3.Zero;
        _interaction.Camera!.LookAt(seat.GlobalPosition);
        await BoundedWait.SyncPhysicsFrames(AimFrames);

        AssertBool(ReferenceEquals(_interaction.Target, target))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected {target.Name}")
            .IsTrue();
    }

    // Taking a card off its seat builds it again under the camera while the old body still lies on the seat, and the
    // level must not take either back once the frames after the click have run: before the hand took cards out of
    // play, a card ended up both in the hand and locked in a seat.
    [TestCase("Slot1")]
    public async Task AStockedCardIsTakenBackIntoTheHandByClickingIt(string seatName)
    {
        var signature = _card.Signature;
        AssertBool(_hand.TryTake(_card)).IsTrue();
        var (target, seat) = TargetOf(_cardShelf, seatName);
        await AimAt(seat);
        _leftClick!.Invoke(new MouseActionArgs(true, false));
        AssertBool(seat.HasCards).IsTrue();

        await AimAt(seat);
        // The prompt names the card in the aimed place by its rarity (#691); this card has no signature: Common.
        AssertThat(_interaction.Prompt).IsEqual("Pick up Common card");
        _leftClick!.Invoke(new MouseActionArgs(true, false));
        await BoundedWait.SyncPhysicsFrames(AimFrames);

        AssertInt(_hand.Count).IsEqual(1);
        var held = (CardController)_hand.Front!;
        AssertThat(held.Signature).IsEqual(signature);
        AssertBool(held.GetParent() == _interaction.Camera).IsTrue();
        AssertBool(held.Freeze).IsTrue();
        AssertThat(held.CollisionLayer).IsEqual(0u);
        AssertInt(target.Level!.Count).IsEqual(0);
    }

    [TestCase]
    public async Task AClickOnAFreeProductSeatStocksTheHeldBooster()
    {
        var booster = NewBooster();
        await BoundedWait.SyncPhysicsFrames(1);
        AssertBool(_hand.TryTake(booster)).IsTrue();
        var (target, seat) = TargetOf(_productShelf, "Slot1");

        await AimAt(seat);
        AssertBool(ReferenceEquals(_interaction.Target, target))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected {target.Name}")
            .IsTrue();
        AssertThat(_interaction.Prompt).IsEqual("Put the booster pack here");
        _leftClick!.Invoke(new MouseActionArgs(true, false));

        AssertInt(_hand.Count).IsEqual(0);
        var stocked = seat.Cards.Single();
        AssertThat(((CardContainer)stocked).Kind).IsEqual(CardContainerKind.Booster);
        AssertBool(stocked.Freeze).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task ACardShelfLevelRefusesAHeldBooster()
    {
        var booster = NewBooster();
        await BoundedWait.SyncPhysicsFrames(1);
        AssertBool(_hand.TryTake(booster)).IsTrue();
        var (target, seat) = TargetOf(_cardShelf, "Slot1");

        await AimAt(seat);
        AssertObject(RouterClicks.PromptAt(_interaction.Router!, target, seat.SeatPosition(0))).IsNull();
        AssertBool(ReferenceEquals(_interaction.Target, target)).IsFalse();
        _leftClick!.Invoke(new MouseActionArgs(true, false));

        AssertBool(ReferenceEquals(_hand.Front, booster)).IsTrue();
        AssertInt(target.Level!.Count).IsEqual(0);
    }

    // The click target that covers the named seat (its place's on the card table, its level's elsewhere), and the seat.
    private static (ShelfLevelTarget Target, DeckSlot Seat) TargetOf(CardShelf shelf, string seatName)
    {
        var seat = shelf.Slots.Single(slot => slot.Name == seatName);
        return (shelf.TargetOf(seat)!, seat);
    }

    // The signatures of the four cards on a row: Common, Rare, Epic and Legendary, so each card has its own name.
    private static readonly CardSignature[] RowSignatures =
    [
        new CardSignature(),
        new CardSignature([1f, -1f, 0f, 0f, 0f, 0f, 0f, 0f]),
        new CardSignature([1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f]),
        new CardSignature([1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f])
    ];

    // Puts one card on each of places 1 to 4 of the card table, in that order, and returns the table's places.
    private IReadOnlyList<DeckSlot> StockRowOfFourCards()
    {
        var level = _cardShelf.Levels.First();
        foreach (var signature in RowSignatures)
            AssertBool(level.Put(new StoredCard(signature, 7, null))).IsTrue();
        return level.Seats;
    }

    private static CardSignature CardIn(DeckSlot place) => ((CardController)place.Cards.Single()).Signature;

    private static string Names(IEnumerable<DeckSlot> places) => string.Join(", ", places.Select(place => place.Name));

    // The places whose click target shows the aim highlight now.
    private static IReadOnlyList<DeckSlot> HighlightedPlaces(CardShelf shelf) =>
        shelf.LevelTargets.Where(target => target.GetChildren().OfType<MeshInstance3D>().Any(mesh => mesh.Visible))
            .Select(target => target.Seat!).ToList();

    // Stands the player StandingDistance in front of the body (shelves face their local -Z) and turns the camera
    // onto it, so the interaction ray reaches it the way a player's aim does.
    private async Task AimAt(Node3D body)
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
    private static Vector3 ShelfFront(Node body)
    {
        var node = body;
        while (node is not CardShelf && node.GetParent() is { } parent)
            node = parent;
        var front = -((Node3D)node).GlobalBasis.Z;
        return new Vector3(front.X, 0f, front.Z).Normalized();
    }

    private CardController NewCard(int index)
    {
        var card = GD.Load<PackedScene>(CardScene).Instantiate<CardController>();
        card.Position = new Vector3(-30f + index, 5f, -34f);
        _shop.GetNode<Node3D>("World").AddChild(card);
        return card;
    }

    private CardContainer NewBooster()
    {
        var booster = GD.Load<PackedScene>(BoosterScene).Instantiate<CardContainer>();
        booster.ContentSeed = Seed;
        booster.Spawning = new RecordingCardSpawner();
        booster.Position = new Vector3(-30f, 5f, -32f);
        _shop.GetNode<Node3D>("World").AddChild(booster);
        return booster;
    }

    private static string Describe(IInteractable? target) =>
        target is Node node ? node.Name.ToString() : "nothing";

}
