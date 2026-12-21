using System.Linq;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     The hand's stack and capacity rules over plain strings: a name starting with "box" stands for a booster box or a
///     cardboard box (exclusive), anything else for a card or a booster pack (one place). Items are listed from the
///     bottom of the stack to the top, and the top one is the front.
/// </summary>
[TestSuite]
public class HandItemsTest
{
    private static HandItems<string> NewHand(params string[] items)
    {
        var hand = new HandItems<string>(item => item.StartsWith("box"));
        foreach (var item in items)
            AssertThat(hand.Add(item)).IsTrue();
        return hand;
    }

    private static string[] Cards(int count) => Enumerable.Range(0, count).Select(i => $"card{i}").ToArray();

    // While a booster opens in the hand it takes, gives and uses nothing, and turning the stack does nothing; a save
    // restore may still set the front.
    [TestCase]
    public static void ABusyHandTakesGivesUsesAndTurnsNothing()
    {
        var busy = false;
        var hand = new HandItems<string>(_ => false, () => busy);
        hand.Add("A");
        hand.Add("B");
        busy = true;

        AssertBool(hand.CanTake("C")).IsFalse();
        AssertBool(hand.Gives("A")).IsFalse();
        AssertThat(hand.UsableFront).IsNull();
        AssertThat(hand.FreeRoom).IsEqual(0);
        AssertThat(hand.RoomFor(new StoredCard(null, 1, null))).IsEqual(0);
        AssertBool(hand.Turn(1)).IsFalse();
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "B" });
        AssertBool(hand.SetFront(0)).IsTrue();
        AssertThat(hand.Front).IsEqual("A");
    }

    [TestCase]
    public static void AFreeHandTakesGivesAndTurns()
    {
        var hand = NewHand("A", "B");

        AssertBool(hand.CanTake("C")).IsTrue();
        AssertBool(hand.CanTake("A")).IsFalse();
        AssertBool(hand.CanTake("box")).IsFalse();
        AssertBool(hand.Gives("A")).IsTrue();
        AssertBool(hand.Gives("C")).IsFalse();
        AssertThat(hand.UsableFront).IsEqual("B");
        AssertThat(hand.FreeRoom).IsEqual(HandItems<string>.MostPlaces - 2);
        AssertThat(hand.RoomFor(new StoredCard(null, 1, null))).IsEqual(HandItems<string>.MostPlaces - 2);
        AssertBool(hand.Turn(1)).IsTrue();
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "A" });
    }

    [TestCase]
    public static void SetFrontTurnsToThatItemAndRefusesAMissingOne()
    {
        var hand = NewHand("A", "B", "C");

        AssertBool(hand.SetFront(0)).IsTrue();
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "C", "A" });
        AssertBool(hand.SetFront(3)).IsFalse();
        AssertBool(hand.SetFront(-1)).IsFalse();
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "C", "A" });
    }

    // A body freed, opened or taken off the hand without it letting go leaves the order, and the rest close up.
    [TestCase]
    public static void PruneDropsWhatIsNoLongerHeldAndKeepsTheOrder()
    {
        var hand = NewHand("A", "B", "C", "D");

        var gone = hand.Prune(item => item is "A" or "C");

        AssertThat(gone.ToArray()).IsEqual(new[] { "B", "D" });
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "C" });
        AssertThat(hand.Front).IsEqual("C");
    }

    // A booster's cards all go into the hand, so it opens only while they fit once the booster has left it.
    [TestCase]
    public static void AFrontBoosterOpensOnlyWhileItsCardsFitOnceItHasLeft()
    {
        var room = HandItems<string>.MostPlaces - CardContainerLayout.ItemsPerContainer;
        var hand = NewHand(Cards(room + 1));

        AssertBool(hand.FrontBoosterFits).IsTrue();
        AssertBool(hand.Add("one more")).IsTrue();
        AssertBool(hand.FrontBoosterFits).IsFalse();
    }

    [TestCase]
    public static void AnEmptyHandHasNoFrontAndItsWholeRoom()
    {
        var hand = NewHand();

        AssertThat(hand.FrontIndex).IsEqual(-1);
        AssertThat(hand.Front).IsNull();
        AssertThat(hand.Room).IsEqual(HandItems<string>.MostPlaces);
    }

    // E1: the cards taken A, B and C lie in that order up the stack, so C, the last one taken, is the front.
    [TestCase]
    public static void TheLastItemTakenIsOnTopAsTheFront()
    {
        var hand = NewHand("A", "booster", "C");

        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "booster", "C" });
        AssertThat(hand.Front).IsEqual("C");
        AssertThat(hand.FrontIndex).IsEqual(2);
    }

    [TestCase]
    public static void TheHandHoldsAtMostOneHundredPlaces()
    {
        var hand = NewHand(Cards(HandItems<string>.MostPlaces - 1));
        AssertThat(hand.Room).IsEqual(1);
        AssertThat(hand.Add("booster")).IsTrue();

        AssertThat(hand.Room).IsEqual(0);
        AssertThat(hand.CanAdd("card100")).IsFalse();
        AssertThat(hand.Add("card100")).IsFalse();
        AssertThat(hand.Count).IsEqual(HandItems<string>.MostPlaces);
    }

    [TestCase]
    public static void ABoxIsTakenOnlyIntoAnEmptyHand()
    {
        var holding = NewHand("card0");

        AssertThat(holding.CanAdd("box")).IsFalse();
        AssertThat(holding.Add("box")).IsFalse();
        AssertThat(NewHand().CanAdd("box")).IsTrue();
    }

    [TestCase]
    public static void NothingJoinsAHeldBox()
    {
        var hand = NewHand("box");

        AssertThat(hand.HoldsExclusive).IsTrue();
        AssertThat(hand.Room).IsEqual(0);
        AssertThat(hand.CanAdd("card0")).IsFalse();
        AssertThat(hand.CanAdd("box2")).IsFalse();
    }

    // E2: one wheel step up from A, B, C (C on top) brings B to the top and sends C to the bottom.
    [TestCase]
    public static void OneWheelStepUpBringsTheNextItemToTheTopAndSendsTheOldTopToTheBottom()
    {
        var hand = NewHand("A", "B", "C");

        hand.Rotate(+1);

        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "C", "A", "B" });
        AssertThat(hand.Front).IsEqual("B");
    }

    [TestCase]
    public static void AWheelStepDownBringsTheBottomItemToTheTop()
    {
        var hand = NewHand("A", "B", "C");

        hand.Rotate(-1);
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "C", "A" });
        AssertThat(hand.Front).IsEqual("A");

        hand.Rotate(+1);
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "B", "C" });
    }

    [TestCase]
    public static void TurningTheStackByAllItsItemsLeavesItAsItWas()
    {
        var hand = NewHand("A", "B", "C");

        hand.Rotate(+3);
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "B", "C" });

        hand.Rotate(-4);
        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "C", "A" });
    }

    [TestCase]
    public static void ScrollingAnEmptyOrOneItemHandChangesNothing()
    {
        var empty = NewHand();
        empty.Rotate(+1);
        AssertThat(empty.FrontIndex).IsEqual(-1);

        var one = NewHand("card0");
        one.Rotate(-1);
        AssertThat(one.FrontIndex).IsEqual(0);
    }

    // E3: a card taken into the stack lands on top as the front, and the items under it keep their order.
    [TestCase]
    public static void ATakenItemLandsOnTopAsTheFront()
    {
        var hand = NewHand("A", "B", "C");

        hand.Add("D");

        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "A", "B", "C", "D" });
        AssertThat(hand.Front).IsEqual("D");
    }

    [TestCase]
    public static void ATakenItemLandsOnTopOfATurnedStackWithoutReorderingIt()
    {
        var hand = NewHand("A", "B", "C");
        hand.Rotate(+1);

        hand.Add("D");

        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "C", "A", "B", "D" });
        AssertThat(hand.Front).IsEqual("D");
    }

    [TestCase]
    public static void RemovingTheTopMakesTheItemUnderItTheFront()
    {
        var hand = NewHand("A", "B", "C");

        hand.Remove("C");

        AssertThat(hand.Front).IsEqual("B");
    }

    [TestCase]
    public static void RemovingAnItemUnderTheTopKeepsTheFrontAndTheOrder()
    {
        var hand = NewHand("A", "B", "C");

        hand.Remove("A");

        AssertThat(hand.Items.ToArray()).IsEqual(new[] { "B", "C" });
        AssertThat(hand.Front).IsEqual("C");
        AssertThat(hand.FrontIndex).IsEqual(1);
    }

    [TestCase]
    public static void RemovingTheOnlyItemLeavesNoFront()
    {
        var hand = NewHand("box");

        AssertThat(hand.Remove("box")).IsTrue();

        AssertThat(hand.FrontIndex).IsEqual(-1);
        AssertThat(hand.Count).IsEqual(0);
        AssertThat(hand.Remove("box")).IsFalse();
    }

    // The right button opens a booster in front only while the hand has room for its 8 cards once it has left.
    [TestCase]
    public static void ABoosterInFrontOfFiftyItemsHasRoomForItsCards()
    {
        var hand = NewHand([.. Cards(49), "booster"]);

        AssertThat(hand.RoomOnceFrontLeaves).IsGreaterEqual(8);
        hand.Remove("booster");
        foreach (var card in Enumerable.Range(0, 8).Select(i => $"new{i}"))
            AssertThat(hand.Add(card)).IsTrue();
        AssertThat(hand.Count).IsEqual(57);
    }

    [TestCase]
    public static void ABoosterInFrontOfNinetyFourItemsHasNoRoomForItsCards()
    {
        AssertThat(NewHand([.. Cards(93), "booster"]).RoomOnceFrontLeaves).IsEqual(7);
        AssertThat(NewHand([.. Cards(92), "booster"]).RoomOnceFrontLeaves).IsEqual(8);
    }

    [TestCase]
    public static void ABoxInFrontLeavesTheWholeHandOnceItHasLeft()
    {
        // A booster box empties its 8 booster packs into the hand it alone held.
        AssertThat(NewHand("box").RoomOnceFrontLeaves).IsEqual(HandItems<string>.MostPlaces);
    }
}
