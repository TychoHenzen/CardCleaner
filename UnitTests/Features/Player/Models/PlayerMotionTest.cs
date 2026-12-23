using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Player.Models;

/// <summary>
///     Walking, jumping, mouse look and the reset of a player who fell or is stuck, decided without the engine.
/// </summary>
[TestSuite]
public class PlayerMotionTest
{
    private const float Speed = 4f;
    private const float Jump = 5f;
    private const float Gravity = 10f;

    // 0.5 is exact in binary, so ten steps make exactly the stuck detector's 5 s window.
    private const float Step = 0.5f;
    private const int WindowSteps = 10;

    private static readonly Vector3 Spawn = new(0f, 1f, 0f);
    private static readonly Vector3 Elsewhere = new(40f, 1f, -25f);

    [TestCase]
    public static void InvertYTurnsTheHeadTheOtherWayForTheSameMouseMove()
    {
        var normal = Motion(Settings(invertY: false)).Look(new Vector2(0f, 10f));
        var inverted = Motion(Settings(invertY: true)).Look(new Vector2(0f, 10f));

        AssertFloat(normal!.Value.PitchDegrees).IsLess(0f);
        AssertFloat(inverted!.Value.PitchDegrees).IsGreater(0f);
    }

    [TestCase]
    public static void MouseLookTurnsByTheSensitivityAndStopsAtThePitchLimits()
    {
        var motion = Motion(Settings());

        var turn = motion.Look(new Vector2(20f, -1000f))!.Value;

        AssertFloat(turn.YawRadians).IsEqualApprox(-10f * 0.0174532924f, 0.0001f);
        AssertThat(turn.PitchDegrees).IsEqual(80f);
        AssertThat(motion.Look(new Vector2(0f, 1000f))!.Value.PitchDegrees).IsEqual(-80f);
        AssertThat(motion.PitchDegrees).IsEqual(-80f);
    }

    [TestCase]
    public static void MouseLookIsIgnoredWithoutSettingsOrControl()
    {
        AssertThat(PlayerMotions.Create().Look(Vector2.One).HasValue).IsFalse();

        var motion = Motion(Settings());
        motion.ControlEnabled = false;

        AssertThat(motion.Look(Vector2.One).HasValue).IsFalse();
        AssertThat(motion.PitchDegrees).IsEqual(0f);
    }

    [TestCase]
    public static void NothingWalksBeforeTheSettingsAreKnown()
    {
        AssertThat(PlayerMotions.Create().Walk(Standing()).HasValue).IsFalse();
    }

    [TestCase]
    public static void ForwardWalksAlongTheWayTheBodyFacesAtTheSettingsSpeed()
    {
        var facingEast = Basis.FromEuler(new Vector3(0f, -System.MathF.PI / 2f, 0f));

        var walk = Motion(Settings()).Walk(Standing(up: 1f, facing: facingEast))!.Value;

        AssertFloat(walk.Velocity.X).IsEqualApprox(Speed, 0.001f);
        AssertFloat(walk.Velocity.Z).IsEqualApprox(0f, 0.001f);
        AssertThat(walk.TryingToMove).IsTrue();
    }

    [TestCase]
    public static void ADiagonalIsNoFasterThanStraightAhead()
    {
        var walk = Motion(Settings()).Walk(Standing(up: 1f, right: 1f))!.Value;

        AssertFloat(new Vector2(walk.Velocity.X, walk.Velocity.Z).Length()).IsEqualApprox(Speed, 0.001f);
    }

    [TestCase]
    public static void JumpingNeedsTheFloorAndGravityAlwaysPulls()
    {
        var motion = Motion(Settings());

        var fromTheFloor = motion.Walk(Standing(jump: true))!.Value;
        var inTheAir = motion.Walk(Standing(jump: true, onFloor: false))!.Value;

        AssertFloat(fromTheFloor.Velocity.Y).IsEqualApprox(Jump - Gravity * Step, 0.001f);
        AssertFloat(inTheAir.Velocity.Y).IsEqualApprox(-Gravity * Step, 0.001f);
    }

    [TestCase]
    public static void WithoutControlTheKeysDoNothingButGravityStillApplies()
    {
        var motion = Motion(Settings());
        motion.ControlEnabled = false;

        var walk = motion.Walk(Standing(up: 1f, jump: true))!.Value;

        AssertThat(walk.Velocity).IsEqual(new Vector3(0f, -Gravity * Step, 0f));
        AssertThat(walk.TryingToMove).IsFalse();
    }

    [TestCase]
    public static void AnActionRunsOnlyWhileThePlayerHasControl()
    {
        var motion = Motion(Settings());
        var runs = 0;
        var action = motion.WhenControlled(() => runs++);

        action();
        motion.ControlEnabled = false;
        action();

        AssertThat(runs).IsEqual(1);
    }

    [TestCase]
    public static void TheSpawnIsRememberedAsTheFirstSafePosition()
    {
        var tracker = Substitute.For<ISafePositionTracker>();

        PlayerMotions.Create().UseSafePositions(tracker, Spawn);

        tracker.Received(1).SetSpawnPosition(Spawn);
        tracker.Received(1).RecordSafePosition(Spawn);
    }

    [TestCase]
    public static void ASafePositionIsRecordedOncePerSecondOfStandingOnTheFloor()
    {
        var tracker = Substitute.For<ISafePositionTracker>();
        var motion = PlayerMotions.Create();
        motion.UseSafePositions(tracker, Spawn);
        tracker.ClearReceivedCalls();

        motion.RecordSafePosition(Elsewhere, true, Step);
        motion.RecordSafePosition(Elsewhere, false, Step);
        tracker.DidNotReceive().RecordSafePosition(Arg.Any<Vector3>());
        motion.RecordSafePosition(Elsewhere, true, Step);

        tracker.Received(1).RecordSafePosition(Elsewhere);
    }

    [TestCase]
    public static void AFallOutOfTheWorldIsResetUnlessTheServiceIsCoolingDown()
    {
        var service = Substitute.For<IPlayerResetService>();
        var motion = PlayerMotions.Create();
        motion.UseResetService(service);

        motion.CheckFall(new Vector3(0f, -49f, 0f));
        service.DidNotReceive().ResetPlayerToSafety();
        service.IsOnCooldown.Returns(true);
        motion.CheckFall(new Vector3(0f, -51f, 0f));
        service.DidNotReceive().ResetPlayerToSafety();
        service.IsOnCooldown.Returns(false);
        motion.CheckFall(new Vector3(0f, -51f, 0f));

        service.Received(1).ResetPlayerToSafety();
    }

    [TestCase]
    public static void APlayerHeldStillAcrossAResetIsReportedStuckAtTheEndOfTheWindowThatHoldsTheReset()
    {
        var service = Substitute.For<IPlayerResetService>();
        var motion = PlayerMotions.Create();
        motion.UseResetService(service);

        HoldAWalkKey(motion, Spawn, WindowSteps / 2);
        motion.Teleported(Elsewhere);
        HoldAWalkKey(motion, Elsewhere, WindowSteps / 2 - 1);
        service.DidNotReceive().ResetPlayerToSafety();
        HoldAWalkKey(motion, Elsewhere, 1);

        service.Received(1).ResetPlayerToSafety();
        AssertThat(motion.ResetCount).IsEqual(1);
    }

    [TestCase]
    public static void AskingForAResetAsksTheService()
    {
        var service = Substitute.For<IPlayerResetService>();
        var motion = PlayerMotions.Create();
        motion.RequestReset(); // Without a service this only warns.

        motion.UseResetService(service);
        motion.RequestReset();

        service.Received(1).ResetPlayerToSafety();
    }

    private static void HoldAWalkKey(IPlayerMotion motion, Vector3 position, int steps)
    {
        for (var step = 0; step < steps; step++)
            motion.CheckStuck(position, Step, true);
    }

    private static IPlayerMotion Motion(IGameSettings settings)
    {
        var motion = PlayerMotions.Create();
        motion.UseSettings(settings);
        return motion;
    }

    private static IGameSettings Settings(bool invertY = false)
    {
        var settings = Substitute.For<IGameSettings>();
        settings.MouseSensitivity = 0.5f;
        settings.InvertY = invertY;
        settings.MinPitch.Returns(-80f);
        settings.MaxPitch.Returns(80f);
        settings.MovementSpeed.Returns(Speed);
        settings.JumpVelocity.Returns(Jump);
        return settings;
    }

    private static WalkInput Standing(float up = 0f, float right = 0f, bool jump = false, bool onFloor = true,
        Basis? facing = null) =>
        new(0f, right, up, 0f, jump, onFloor, facing ?? Basis.Identity, Vector3.Zero, Gravity, Step);
}
