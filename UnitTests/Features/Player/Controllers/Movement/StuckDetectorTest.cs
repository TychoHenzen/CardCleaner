using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;

namespace CardCleaner.Tests.Features.Player.Controllers.Movement;

/// <summary>
///     The stuck check counts only distance the player walked: a spawn far from the origin and a teleport are not
///     movement, so a player held still for a whole window is reported at the end of that window, not one later.
/// </summary>
[TestSuite]
public class StuckDetectorTest
{
    // 0.5 is exact in binary, so ten steps make exactly the 5 s window.
    private const float Step = 0.5f;
    private const int WindowSteps = 10;

    private static readonly Vector3 Spawn = new(120f, 1f, -40f);
    private static readonly Vector3 Elsewhere = new(-60f, 1f, 25f);

    [TestCase]
    public static void APlayerHeldStillAfterSpawningFarFromTheOriginIsStuckAtTheEndOfTheFirstWindow()
    {
        var detector = new StuckDetector();

        AssertBool(RunSteps(detector, Spawn, WindowSteps)).IsTrue();
    }

    [TestCase]
    public static void APlayerHeldStillAfterATeleportIsStuckAtTheEndOfTheWindowThatHoldsIt()
    {
        var detector = new StuckDetector();
        RunSteps(detector, Spawn, WindowSteps / 2);

        detector.Teleported();

        AssertBool(RunSteps(detector, Elsewhere, WindowSteps / 2)).IsTrue();
    }

    [TestCase]
    public static void AWalkingPlayerIsNotStuck()
    {
        var detector = new StuckDetector();
        var stuck = false;
        for (var step = 0; step < WindowSteps; step++)
            stuck |= detector.Update(Spawn + Vector3.Right * step, Step, hasMovementInput: true);

        AssertBool(stuck).IsFalse();
    }

    [TestCase]
    public static void ADistanceWalkedAfterATeleportStillCounts()
    {
        var detector = new StuckDetector();
        detector.Update(Spawn, Step, hasMovementInput: true);
        detector.Teleported();
        var stuck = false;
        for (var step = 0; step < WindowSteps; step++)
            stuck |= detector.Update(Elsewhere + Vector3.Right * step, Step, hasMovementInput: true);

        AssertBool(stuck).IsFalse();
    }

    [TestCase]
    public static void APlayerWithNoMovementInputIsNotStuck()
    {
        var detector = new StuckDetector();
        var stuck = false;
        for (var step = 0; step < WindowSteps; step++)
            stuck |= detector.Update(Spawn, Step, hasMovementInput: false);

        AssertBool(stuck).IsFalse();
    }

    // Holds the movement key for <steps> steps at <position>; whether the last step closed a window that was stuck.
    private static bool RunSteps(StuckDetector detector, Vector3 position, int steps)
    {
        var stuck = false;
        for (var step = 0; step < steps; step++)
            stuck = detector.Update(position, Step, hasMovementInput: true);
        return stuck;
    }
}
