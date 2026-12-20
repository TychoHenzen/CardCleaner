using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Tests.Features.Shop.Shelves;

[TestSuite]
public class CloseUpTrackerTest
{
    [TestCase]
    public void AFallingCountQueuesOneCloseUp()
    {
        ICloseUpTracker tracker = CloseUpTrackers.Create();
        tracker.Reset(3);

        AssertThat(tracker.Observe(2, false)).IsTrue();
        AssertThat(tracker.Observe(1, false)).IsFalse();
    }

    [TestCase]
    public void ARisingOrSameCountQueuesNothing()
    {
        ICloseUpTracker tracker = CloseUpTrackers.Create();
        tracker.Reset(2);

        AssertThat(tracker.Observe(2, false)).IsFalse();
        AssertThat(tracker.Observe(3, false)).IsFalse();
    }

    [TestCase]
    public void ACardDisplayNeverClosesUp()
    {
        ICloseUpTracker tracker = CloseUpTrackers.Create();
        tracker.Reset(3);

        AssertThat(tracker.Observe(1, true)).IsFalse();
    }

    [TestCase]
    public void ACloseUpThatFindsTheStockInOrderOrOutOfTheTreeDoesNothing()
    {
        ICloseUpTracker tracker = CloseUpTrackers.Create();
        tracker.Reset(2);
        tracker.Observe(1, false);

        AssertThat(tracker.Begin(false, false)).IsFalse();
        AssertThat(tracker.Begin(true, true)).IsFalse();
        AssertThat(tracker.Closing).IsFalse();
    }

    [TestCase]
    public void ACloseUpUnderWayIsMarkedAndAnotherCanQueueAfterItEnds()
    {
        ICloseUpTracker tracker = CloseUpTrackers.Create();
        tracker.Reset(3);
        tracker.Observe(2, false);

        AssertThat(tracker.Begin(true, false)).IsTrue();
        AssertThat(tracker.Closing).IsTrue();
        AssertThat(tracker.Observe(1, false)).IsFalse();

        tracker.Complete(2);

        AssertThat(tracker.Closing).IsFalse();
        AssertThat(tracker.Observe(1, false)).IsTrue();
    }
}
