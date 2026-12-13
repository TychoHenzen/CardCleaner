using System;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     A click on free space on the card table puts the hand's front card into the place the player aims at, and a
///     click on a card takes it. A click on free space on a product shelf stocks the level's next free seat. The
///     interaction ray runs for real from the camera aimed at the seat, and a level refuses stock its shelf kind does
///     not take. Items move as records, so the stocked card is a new body with the same signature. The per-place rules
///     of the card table (which card a click picks up, what is marked) are in <see
///     cref="ShopCardTablePlaceSceneTest" />.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopShelfStockSceneTest : ShopShelfSceneTestBase
{
    // How far from flat a card on the card table may lie (the issue's bound).
    private const float MaxCardTiltDegrees = 15f;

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
}
