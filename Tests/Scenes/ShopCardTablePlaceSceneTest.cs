using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     Each place of the card table is its own click target (#691). With cards in places 1 to 4 of a row, aiming at
///     place 2 marks that place only and names its card, a click picks up that card and leaves the cards of the other
///     places where they are, and a card held in the hand goes into the empty place that is aimed at. Shift keeps its
///     rule of taking as many cards as the hand has room for, from a stocked place. The interaction ray runs for real
///     from the camera aimed at the place.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopCardTablePlaceSceneTest : ShopShelfSceneTestBase
{
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";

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

    // E1 (#717): five cards lie on the card table and the player, with an empty hand, aims at the cards and holds
    // Shift. The prompt calls the furniture the card table, as the player bought it, not a shelf.
    [TestCase]
    public async Task ShiftAimedAtFiveCardsOnTheCardTableNamesTheCardTable()
    {
        var level = _cardShelf.Levels.First();
        for (var i = 0; i < 5; i++)
            AssertBool(level.Put(new StoredCard(RowSignatures[i % RowSignatures.Length], 7 + i, null))).IsTrue();

        await AimAt(level.Seats[1]);

        var aimed = _interaction.Target;
        AssertBool(aimed is ShelfLevelTarget)
            .OverrideFailureMessage($"aimed at {Describe(aimed)}, expected a place of the card table").IsTrue();
        AssertThat(RouterClicks.PromptAt(_interaction.Router!, aimed!, level.Seats[1].SeatPosition(0), shift: true))
            .IsEqual("Take 5 cards from the card table (5 in it)");
        await BoundedWait.ForQueuedFrees();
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

    // An open cardboard box in the hand puts whatever the key, so a place that already holds a card is no target for
    // it (review of the pull request for #691): the aim marks nothing and promises no put, and neither a plain nor a
    // Shift click moves the box's card into the level's first free place.
    [TestCase]
    public async Task AnOpenBoxAimedAtAnOccupiedPlaceOffersNoPut()
    {
        var places = StockRowOfFourCards();
        var box = CarryOpenBoxWithACard();
        var held = box.Remaining;
        var target = _cardShelf.TargetOf(places[1])!;
        var point = places[1].SeatPosition(0);

        await AimAt(places[1]);

        AssertBool(HighlightedPlaces(_cardShelf).Any())
            .OverrideFailureMessage($"highlighted: {Names(HighlightedPlaces(_cardShelf))}").IsFalse();
        AssertThat(_interaction.Prompt).IsEqual(string.Empty);
        AssertThat(RouterClicks.PromptAt(_interaction.Router!, target, point)).IsNull();
        AssertThat(RouterClicks.PromptAt(_interaction.Router!, target, point, shift: true)).IsNull();
        AssertBool(RouterClicks.ClickAt(_interaction.Router!, target, point, shift: true)).IsFalse();
        AssertThat(_cardShelf.Levels.First().Count).IsEqual(RowSignatures.Length);
        AssertThat(box.Remaining).IsEqual(held);
    }

    // The other half of the occupied-place rule: an empty place is where the box's card belongs, so the plan puts it
    // there and the prompt promises exactly that put.
    [TestCase]
    public async Task AnOpenBoxAimedAtAnEmptyPlacePutsItsCardThere()
    {
        var places = StockRowOfFourCards();
        var box = CarryOpenBoxWithACard();
        var held = box.Remaining;

        await AimAt(places[5]);
        AssertThat(_interaction.Prompt).IsEqual("Put the card here");
        _leftClick!.Invoke(new MouseActionArgs(true, false));

        AssertBool(places[5].HasCards).IsTrue();
        AssertThat(_cardShelf.Levels.First().Count).IsEqual(RowSignatures.Length + 1);
        AssertThat(box.Remaining).IsEqual(held - 1);
        await BoundedWait.ForQueuedFrees();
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

    // A cardboard box with its flaps open and a card put in last (a new box ships with eight booster boxes), carried in
    // the hand.
    private CardContainer CarryOpenBoxWithACard()
    {
        var box = GD.Load<PackedScene>(BoxScene).Instantiate<CardContainer>();
        box.Position = new Vector3(-30f, 5f, -36f);
        _shop.GetNode<Node3D>("World").AddChild(box);
        AssertBool(_hand.TryTake(box)).IsTrue();
        AssertBool(box.SetLidOpen(true, instantly: true)).IsTrue();
        AssertBool(box.Storage!.Put(new StoredCard(RowSignatures[0], 7, null))).IsTrue();
        return box;
    }

    private static CardSignature CardIn(DeckSlot place) => ((CardController)place.Cards.Single()).Signature;

    private static string Names(IEnumerable<DeckSlot> places) => string.Join(", ", places.Select(place => place.Name));

    // The places whose click target shows the aim highlight now.
    private static IReadOnlyList<DeckSlot> HighlightedPlaces(CardShelf shelf) =>
        shelf.LevelTargets.Where(target => target.GetChildren().OfType<MeshInstance3D>().Any(mesh => mesh.Visible))
            .Select(target => target.Seat!).ToList();
}
