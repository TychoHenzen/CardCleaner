using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.People;
using Godot;
using static CardCleaner.Tests.Features.Shop.Customers.VisitRig;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class CustomerVisitCheckoutTest
{
    private static VisitRig Visit() => new();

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
