using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Tests.Features.Hand.Models;

[TestSuite]
public class PileThrowTest
{
    // The view of a player who looks level, along -Z.
    private static readonly Vector3 Ahead = new(0f, 0f, -1f);

    // A pile of 150 cards weighs 7.5 kg and leaves the hand at 5 m/s: a heavy toss.
    [TestCase]
    public static void AHundredAndFiftyCardPileLeavesAtFiveMetresASecond()
    {
        AssertThat(PileThrow.Speed(150)).IsEqualApprox(5f, 1e-4f);
        AssertThat(PileThrow.Velocity(Ahead, 150).Length()).IsEqualApprox(5f, 1e-3f);
    }

    [TestCase]
    public static void AHeavierPileLeavesMoreSlowlyWithinTheLeastAndMostSpeed()
    {
        AssertThat(PileThrow.Speed(300)).IsLess(PileThrow.Speed(150));
        AssertThat(PileThrow.Speed(1_000_000)).IsEqual(PileThrow.LeastSpeed);
        AssertThat(PileThrow.Speed(1)).IsEqual(PileThrow.MostSpeed);
    }

    // The toss goes the way the view looks, and a little above it so it flies rather than drops.
    [TestCase]
    public static void ThePileFliesAlongTheViewAndRises()
    {
        var velocity = PileThrow.Velocity(Ahead, 150);

        AssertThat(velocity.Z).IsLess(0f);
        AssertThat(velocity.X).IsEqualApprox(0f, 1e-5f);
        AssertThat(velocity.Y).IsGreater(0f);
        AssertThat(velocity.Y).IsLess(-velocity.Z);
    }

    [TestCase]
    public static void ThePileFliesTheWayTheViewTurns()
    {
        var velocity = PileThrow.Velocity(new Vector3(1f, 0f, 0f), 150);

        AssertThat(velocity.X).IsGreater(0f);
        AssertThat(velocity.Z).IsEqualApprox(0f, 1e-5f);
    }
}
