using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class CustomerVisitTest
{
    private static readonly Vector3 Counter = new(0f, 0f, 5f);
    private static readonly Vector3 Exit = new(9f, 0f, 9f);
    private static readonly Vector3 StandA = new(1f, 0f, 1f);
    private static readonly Vector3 StandB = new(2f, 0f, 2f);
    private static readonly Vector3 LevelA = new(1f, 1f, 2f);
    private static readonly Vector3 LevelB = new(2f, 1f, 3f);

    private sealed class Complaints : IComplaintLog
    {
        public List<string> Reasons { get; } = new();

        public void Add(string reason) => Reasons.Add(reason);
    }

    // The effect types are internal, which GdUnit's dynamic AssertThat cannot read, so compare them as booleans.
    private static void AssertEffect(VisitEffect actual, VisitEffect expected) =>
        AssertBool(actual == expected).OverrideFailureMessage($"expected {expected}, but was {actual}").IsTrue();

    private static void AssertEffect(VisitEffectKind actual, VisitEffectKind expected) =>
        AssertBool(actual == expected).OverrideFailureMessage($"expected {expected}, but was {actual}").IsTrue();

    private static PlannedPick Buy(string id, int price = 4) =>
        new(new ShelfOffer(id, price, price), new BuyOutcome(true, null));

    private static PlannedPick Refuse(string id) =>
        new(new ShelfOffer(id, 9, 4), new BuyOutcome(false, RefusalReason.PriceTooHigh));

    private static (CustomerVisit Visit, FakeShelves Shelves, Complaints Log) Visit()
    {
        var shelves = new FakeShelves();
        var log = new Complaints();
        return (new CustomerVisit(shelves, () => "customer") { HasHandoff = true, Complaints = log }, shelves, log);
    }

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

    [TestCase]
    public static void ACustomerAtTheCounterHandsItsBasketOverAndWaits()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a", 7)], Counter, Exit, null);
        visit.Arrived(2f);
        visit.ActStarted(0f);

        var atCounter = visit.Arrived(2f);
        var handoff = visit.ActStarted(0f);

        AssertEffect(atCounter, VisitEffect.Act(FigureClip.HandOver, null, true));
        AssertEffect(handoff.Kind, VisitEffectKind.Handoff);
        AssertThat(visit.State).IsEqual(CustomerState.Queued);
        AssertThat(visit.Basket.Total).IsEqual(7);
        AssertBool(visit.Waiting).IsTrue();
        AssertThat(shelves.CarriedCount).IsEqual(0);
    }

    [TestCase]
    public static void WithNoCheckoutHandoffTheCustomerReturnsWhatItCarriesAndLeaves()
    {
        var (visit, shelves, _) = Visit();
        visit.HasHandoff = false;
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);
        visit.ActStarted(0f);
        visit.Arrived(2f);

        var effect = visit.ActStarted(0f);

        AssertEffect(effect, VisitEffect.Walk(Exit));
        AssertThat(shelves.Returned).IsEqual(1);
        AssertThat(visit.State).IsEqual(CustomerState.Leaving);
    }

    [TestCase]
    public static void AWaitingCustomerWalksToItsSpotAndFacesTheCounter()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);
        visit.ActStarted(0f);
        visit.Arrived(2f);
        visit.ActStarted(0f);

        var effect = visit.QueueAt(new QueueSpot(1f, 2f, 3f));
        var arrived = visit.Arrived(2f);

        AssertEffect(effect, VisitEffect.Walk(new Vector3(1f, 2f, 3f)));
        AssertEffect(arrived.Kind, VisitEffectKind.FaceCounter);
    }

    [TestCase]
    public static void ACustomerThatIsNotWaitingIgnoresTheQueueAndLeave()
    {
        var (visit, _, _) = Visit();

        AssertEffect(visit.QueueAt(new QueueSpot(1f, 2f, 3f)), VisitEffect.None);
        AssertEffect(visit.Leave(), VisitEffect.None);
        AssertBool(visit.Waiting).IsFalse();
    }

    [TestCase]
    public static void LeavingSendsAWaitingCustomerToTheExit()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);
        visit.ActStarted(0f);
        visit.Arrived(2f);
        visit.ActStarted(0f);

        AssertEffect(visit.Leave(), VisitEffect.Walk(Exit));
        AssertBool(visit.Waiting).IsFalse();
    }

    [TestCase]
    public static void GivingUpReturnsTheStockAndLeavesAndAFinishedWalkEndsTheVisit()
    {
        var (visit, shelves, _) = Visit();
        shelves.Level("a", StandA, LevelA);
        visit.Begin([Buy("a")], Counter, Exit, null);
        visit.Arrived(2f);

        var leaving = visit.GiveUp();
        var finished = visit.GiveUp();

        AssertEffect(leaving, VisitEffect.Walk(Exit));
        AssertThat(shelves.Returned).IsEqual(2);
        AssertEffect(finished.Kind, VisitEffectKind.Finish);
    }

    [TestCase]
    public static void ReachingTheExitFinishesTheVisitAndFinishedIsRaisedOnce()
    {
        var (visit, _, _) = Visit();
        visit.Begin([], Counter, Exit, null);
        visit.ActStarted(0f);

        var effect = visit.Arrived(2f);

        AssertEffect(effect.Kind, VisitEffectKind.Finish);
        AssertBool(visit.TryRaiseFinished()).IsTrue();
        AssertBool(visit.TryRaiseFinished()).IsFalse();
        AssertBool(visit.Waiting).IsFalse();
    }
}
