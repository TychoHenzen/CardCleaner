using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.People;
using Godot;
using static CardCleaner.Tests.Features.Shop.Customers.VisitRig;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class CustomerVisitTest
{
    private static VisitRig Visit() => new();

    [TestCase]
    public static void ACustomerWalksToTheStandPointOfItsFirstPick()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);

        var effect = visit.Begin([Buy("a")], Counter, Exit, null);

        AssertEffect(effect, VisitEffect.Walk(StandA));
        AssertBool(visit.Walking).IsTrue();
        AssertThat(visit.State).IsEqual(CustomerState.Entering);
    }

    [TestCase]
    public static void APickWhoseLevelIsGoneIsSkipped()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("b", StandB, LevelB);

        var effect = visit.Begin([Buy("a"), Buy("b")], Counter, Exit, null);

        AssertEffect(effect, VisitEffect.Walk(StandB));
    }

    [TestCase]
    public static void ArrivingAtABuyingPickFacesTheLevelAndPicksTheItemUp()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);

        var effect = visit.Arrived(2f);

        AssertEffect(effect, VisitEffect.Act(FigureClip.PickUp, LevelA));
        AssertThat(shelves.CarriedCount).IsEqual(1);
        AssertBool(visit.Walking).IsFalse();
    }

    [TestCase]
    public static void TheCustomerStandsForTheLengthOfTheClipThenWalksOn()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);

        AssertEffect(visit.ActStarted(0.5f), VisitEffect.None);
        AssertEffect(visit.Tick(0.4), VisitEffect.None);
        var effect = visit.Tick(0.2);

        AssertEffect(effect, VisitEffect.Walk(Counter));
        AssertThat(visit.State).IsEqual(CustomerState.ToCounter);
    }

    [TestCase]
    public static void WithNoClipTimeTheCustomerWalksOnAtOnce()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);

        AssertEffect(visit.ActStarted(0f), VisitEffect.Walk(Counter));
    }

    [TestCase]
    public static void ALevelThatWillNotGiveItsItemUpIsFacedButNothingIsShown()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        shelves.Takes = false;
        visit.Begin([Buy("a")], Counter, Exit, null);

        var effect = visit.Arrived(2f);

        AssertEffect(effect, VisitEffect.Act(null, LevelA));
        AssertThat(shelves.CarriedCount).IsEqual(0);
    }

    [TestCase]
    public static void ALevelWhoseStockIsGoneIsSkippedAndTheCustomerComplainsOnlyOfHavingNothing()
    {
        var (visit, shelves, log) = Visit();
        shelves.Approach["a"] = StandA;
        visit.Begin([Buy("a")], Counter, Exit, null);

        var effect = visit.Arrived(2f);

        AssertEffect(effect.Kind, VisitEffectKind.Act);
        AssertThat(log.Reasons.Count).IsEqual(1);
        AssertThat(log.Reasons[0]).IsEqual(RefusalText.NothingInStock);
        AssertThat(effect.Clip).IsEqual(FigureClip.Refuse);
    }

    [TestCase]
    public static void ARefusedPriceIsComplainedAboutAndShownAsAShakeOfTheHead()
    {
        var (visit, shelves, log) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Refuse("a")], Counter, Exit, null);

        var effect = visit.Arrived(2f);

        AssertEffect(effect, VisitEffect.Act(FigureClip.Refuse, LevelA));
        AssertThat(log.Reasons).ContainsExactly(RefusalText.PriceTooHigh);
        AssertThat(shelves.CarriedCount).IsEqual(0);
    }

    [TestCase]
    public static void ACustomerWithNothingToBuyAndNoBrowsePointComplainsOnceAndLeaves()
    {
        var (visit, _, log) = Visit();

        var effect = visit.Begin([], Counter, Exit, null);
        var leaving = visit.ActStarted(0f);

        AssertEffect(effect, VisitEffect.Act(FigureClip.Refuse));
        AssertEffect(leaving, VisitEffect.Walk(Exit));
        AssertThat(visit.State).IsEqual(CustomerState.Leaving);
        AssertThat(log.Reasons).ContainsExactly(RefusalText.NothingInStock);
    }

    [TestCase]
    public static void ACustomerWithNothingToBuyLooksAtItsBrowsePointFirst()
    {
        var (visit, _, log) = Visit();
        var browse = new Vector3(4f, 0f, 4f);

        var effect = visit.Begin([], Counter, Exit, browse);

        AssertEffect(effect, VisitEffect.Walk(browse));
        AssertThat(visit.State).IsEqual(CustomerState.Browsing);
        AssertEffect(visit.Arrived(2f), VisitEffect.None);
        AssertEffect(visit.Tick(1.9), VisitEffect.None);
        AssertThat(log.Reasons.Count).IsEqual(0);
        AssertEffect(visit.Tick(0.2), VisitEffect.Act(FigureClip.Refuse));
        AssertThat(log.Reasons).ContainsExactly(RefusalText.NothingInStock);
    }

    [TestCase]
    public static void ACustomerThatAlreadyComplainedLeavesWithoutComplainingAgain()
    {
        var (visit, shelves, log) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Refuse("a")], Counter, Exit, null);
        visit.Arrived(2f);

        var effect = visit.ActStarted(0f);

        AssertEffect(effect, VisitEffect.Walk(Exit));
        AssertThat(log.Reasons.Count).IsEqual(1);
    }
}
