using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class RevealTimelineTest
{
    private const int Cards = 8;
    private const float Frame = 1f / 60f;

    // Runs the timeline frame by frame until it is over and records every step.
    private static List<RevealStep> Run(IRevealTimeline timeline, float frame = Frame)
    {
        var steps = new List<RevealStep>();
        for (var i = 0; i < 1000 && !timeline.IsOver; i++)
            steps.Add(timeline.Advance(frame));

        return steps;
    }

    [TestCase]
    public static void NoCardLeavesBeforeTheStripIsTornOff()
    {
        var timeline = RevealTimelines.Create(Cards);

        var step = timeline.Advance(BoosterRevealPlan.ReleaseAt(0) - 0.01f);

        AssertThat(step.ReleaseCount).IsEqual(0);
        AssertThat(timeline.TearProgress).IsLess(1f);
        AssertThat(timeline.PresentEase).IsEqual(1f);
    }

    [TestCase]
    public static void CardsLeaveOneAtATimeInOrderAndASlowFrameNeverReleasesTwo()
    {
        var timeline = RevealTimelines.Create(Cards);

        var slow = timeline.Advance(10f);
        var released = new List<int>();
        if (slow.ReleaseCount > 0)
            released.Add(slow.FirstRelease);

        AssertThat(slow.ReleaseCount).IsEqual(1);
        AssertThat(slow.FirstRelease).IsEqual(0);

        var steps = Run(timeline, 10f);
        foreach (var step in steps.Where(step => step.ReleaseCount > 0))
        {
            AssertThat(step.ReleaseCount).IsEqual(1);
            released.Add(step.FirstRelease);
        }

        AssertThat(released.ToArray()).ContainsExactly(Enumerable.Range(0, Cards).ToArray());
    }

    [TestCase]
    public static void TheCardsSpreadAfterTheyLeaveThenSlideIntoTheHandOnceAndAreGivenWhenTheSlideEnds()
    {
        var timeline = RevealTimelines.Create(Cards);

        var steps = Run(timeline);

        var start = steps.FindIndex(step => step.StartSlide);
        var give = steps.FindIndex(step => step.Give);
        AssertThat(steps.Count(step => step.StartSlide)).IsEqual(1);
        AssertThat(steps.Count(step => step.Give)).IsEqual(1);
        AssertThat(start).IsGreaterEqual(0);
        AssertThat(give).IsGreater(start);
        AssertThat(steps.Take(start + 1).Any(step => step.Sliding)).IsFalse();
        AssertThat(steps.Skip(start + 1).All(step => step.Sliding)).IsTrue();
        AssertThat(steps[give].SlideEase).IsEqual(1f);
        AssertThat(timeline.IsOver).IsTrue();
    }

    [TestCase]
    public static void TheSlideBeginsOnlyOnceEveryCardIsOutAndTheFanHasBeenShown()
    {
        var timeline = RevealTimelines.Create(Cards);
        var plan = new BoosterRevealPlan(Cards);

        var time = 0f;
        var started = false;
        while (!started)
        {
            time += Frame;
            started = timeline.Advance(Frame).StartSlide;
        }

        // The slide starts on the first frame at or after the plan's start, never before the fan has been shown.
        AssertThat(time).IsGreaterEqual(plan.IntoHandStart);
        AssertThat(time).IsLess(plan.IntoHandStart + 2 * Frame);
    }

    [TestCase]
    public static void TheRiseOfACardFollowsItsRelease()
    {
        var timeline = RevealTimelines.Create(Cards);

        timeline.Advance(BoosterRevealPlan.ReleaseAt(3) + BoosterRevealPlan.Rise / 2f);

        AssertThat(timeline.RiseEase(3)).IsEqualApprox(0.5f, 0.0001f);
        AssertThat(timeline.RiseEase(7)).IsEqual(0f);
    }

    [TestCase]
    public static void TheEmptyWrapperShrinksToASliverAndNeverToNothing()
    {
        var timeline = RevealTimelines.Create(Cards);

        AssertThat(timeline.VanishScale).IsEqual(1f);
        timeline.Advance(100f);

        AssertThat(timeline.VanishScale).IsEqual(0.01f);
    }

    [TestCase]
    public static void FinishLetsEveryCardOutAtOnceAndGivesThemAll()
    {
        var timeline = RevealTimelines.Create(Cards);
        // A slow frame lets one card out, so three frames let out three.
        for (var i = 0; i < 3; i++)
            timeline.Advance(10f);

        var step = timeline.Finish();

        AssertThat(step.FirstRelease).IsEqual(3);
        AssertThat(step.ReleaseCount).IsEqual(Cards - 3);
        AssertThat(step.Give).IsTrue();
        AssertThat(timeline.IsOver).IsTrue();
        AssertThat(timeline.TearProgress).IsEqual(1f);
        AssertThat(timeline.Finish()).IsEqual(default(RevealStep));
        AssertThat(timeline.Advance(1f)).IsEqual(default(RevealStep));
    }

    [TestCase]
    public static void AnAbandonedOpeningHandsOutOnlyOnceAndNothingAdvancesAfterIt()
    {
        var timeline = RevealTimelines.Create(Cards);
        timeline.Advance(BoosterRevealPlan.ReleaseAt(1) + 0.001f);

        AssertThat(timeline.Abandon()).IsTrue();
        AssertThat(timeline.Abandon()).IsFalse();
        AssertThat(timeline.IsOver).IsTrue();
        AssertThat(timeline.Advance(1f)).IsEqual(default(RevealStep));
    }

    [TestCase]
    public static void AnOpeningThatIsOverCannotBeAbandoned()
    {
        var timeline = RevealTimelines.Create(Cards);
        Run(timeline);

        AssertThat(timeline.Abandon()).IsFalse();
    }

    [TestCase]
    public static void ABoosterWithNoCardsStillSlidesAndEnds()
    {
        var timeline = RevealTimelines.Create(0);

        var steps = Run(timeline);

        AssertThat(steps.Count(step => step.ReleaseCount > 0)).IsEqual(0);
        AssertThat(steps.Count(step => step.Give)).IsEqual(1);
    }
}
