using CardCleaner.Scripts.Features.Shop.Customers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class WalkProgressTest
{
    private static readonly Vector3 Origin = Vector3.Zero;
    private static readonly Vector3 Target = new(5f, 0f, 0f);

    private static WalkProgress Started()
    {
        var progress = new WalkProgress();
        progress.Start(Target, Origin);
        return progress;
    }

    [TestCase(4.3f, false)]
    [TestCase(4.4f, true)]
    [TestCase(5f, true)]
    public static void TheBodyHasArrivedWithinSixTenthsOfAMetreSeenFromAbove(float x, bool arrived)
    {
        AssertBool(Started().HasArrived(new Vector3(x, 3f, 0f))).IsEqual(arrived);
    }

    [TestCase]
    public static void ThePathSettlesAfterThreeSteps()
    {
        var progress = Started();

        for (var step = 0; step < 3; step++)
        {
            progress.Tick();
            AssertBool(progress.IsSettled).IsFalse();
        }

        progress.Tick();
        AssertBool(progress.IsSettled).IsTrue();
    }

    [TestCase]
    public static void StartingAgainUnsettlesThePath()
    {
        var progress = Started();
        for (var step = 0; step < 5; step++)
            progress.Tick();

        progress.Start(Target, Origin);

        AssertBool(progress.IsSettled).IsFalse();
    }

    [TestCase]
    public static void TheBodyHeadsFlatTowardTheNextWaypointAtSpeed()
    {
        var velocity = WalkProgress.VelocityToward(Origin, new Vector3(0f, 4f, -2f), 1.6f);

        AssertThat(velocity).IsEqual(new Vector3(0f, 0f, -1.6f));
    }

    [TestCase]
    public static void ABodyOnItsWaypointStandsStill()
    {
        AssertThat(WalkProgress.VelocityToward(Origin, new Vector3(0.005f, 2f, 0.005f), 1.6f)).IsEqual(Vector3.Zero);
    }

    [TestCase]
    public static void ABodyThatMovesLessThanATenthOfAMetreIsStuckAfterTheStuckSeconds()
    {
        var progress = Started();

        AssertBool(progress.IsStuck(new Vector3(0.05f, 0f, 0f), 7.9, 8f)).IsFalse();
        AssertBool(progress.IsStuck(new Vector3(0.05f, 0f, 0f), 0.2, 8f)).IsTrue();
    }

    [TestCase]
    public static void ProgressStartsTheStuckTimeOver()
    {
        var progress = Started();
        progress.IsStuck(Origin, 7.9, 8f);

        AssertBool(progress.IsStuck(new Vector3(0.2f, 0f, 0f), 0.2, 8f)).IsFalse();
        AssertBool(progress.IsStuck(new Vector3(0.2f, 0f, 0f), 7.7, 8f)).IsFalse();
        AssertBool(progress.IsStuck(new Vector3(0.2f, 0f, 0f), 0.4, 8f)).IsTrue();
    }
}
