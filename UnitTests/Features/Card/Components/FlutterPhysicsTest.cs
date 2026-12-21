using System;
using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class FlutterPhysicsTest
{
    private static readonly FlutterCoefficients Defaults = new(1f, 0.5f, 0.2f, 0.05f, 0.1f);
    private static readonly FlutterNoise NoNoise = new(0f, 0f, 0f, 0f);

    // The card's face normal and a velocity across it, so lift and both flutters have a direction.
    private static readonly Vector3 Normal = Vector3.Right;
    private static readonly Vector3 Falling = new(0f, -3f, 0f);

    [TestCase]
    public static void ACardAtRestFeelsNoAir()
    {
        AssertThat(FlutterPhysics.IsMoving(new Vector3(0f, 0.005f, 0f))).IsFalse();
        AssertThat(FlutterPhysics.IsMoving(new Vector3(0f, 0.02f, 0f))).IsTrue();
    }

    [TestCase]
    public static void DragPushesAgainstTheMotionWithHalfRhoCdVSquared()
    {
        var forces = FlutterPhysics.Forces(Falling, Normal, 0f, 0f, 0f, Defaults, NoNoise);

        // 0.5 * 1 * 0.5 * 3 * 3 = 2.25, straight up against the fall.
        AssertThat(forces.Drag.IsEqualApprox(new Vector3(0f, 2.25f, 0f))).IsTrue();
    }

    [TestCase]
    public static void DragScalesWithItsNoise()
    {
        var plain = FlutterPhysics.Forces(Falling, Normal, 0f, 0f, 0f, Defaults, NoNoise);
        var noisy = FlutterPhysics.Forces(Falling, Normal, 0f, 0f, 0f, Defaults, new FlutterNoise(0.04f, 0f, 0f, 0f));

        AssertThat(noisy.Drag.IsEqualApprox(plain.Drag * 1.04f)).IsTrue();
    }

    [TestCase]
    public static void LiftKeepsTheDirectionAndSizeItHadBeforeItMoved()
    {
        var forces = FlutterPhysics.Forces(Falling, Normal, 0f, 0f, 0f, Defaults, NoNoise);

        // The lift direction is the wing axis crossed with the normal, which for a normal across the motion lies along
        // the velocity. The move out of the node keeps it as it was.
        AssertThat(forces.Lift.Normalized().IsEqualApprox(Falling.Normalized())).IsTrue();
        // 0.5 * 1 * 0.2 * 3 * 3 = 0.9
        AssertThat(forces.Lift.Length()).IsEqualApprox(0.9f, 1e-4f);
    }

    [TestCase]
    public static void TheTwistTurnsAboutTheNormal()
    {
        var twistOnly = Defaults with { FlutterPitch = 0f };
        // The twist runs at 5 per second, so a clock of pi / 10 puts its sine at 1.
        var forces = FlutterPhysics.Forces(Falling, Normal, MathF.PI / 10f, 0f, 0f, twistOnly, NoNoise);

        // The normal times the sine (1), the twist setting (0.1) and the speed (3).
        AssertThat(forces.Torque.IsEqualApprox(new Vector3(0.3f, 0f, 0f))).IsTrue();
    }

    [TestCase]
    public static void ThePitchTurnsAboutTheWingAxis()
    {
        var pitchOnly = Defaults with { FlutterTwist = 0f };
        // The pitch runs at 4 per second, so a clock of pi / 8 puts its sine at 1. The wing axis is the normal
        // crossed with the velocity, here -Z.
        var forces = FlutterPhysics.Forces(Falling, Normal, MathF.PI / 8f, 0f, 0f, pitchOnly, NoNoise);

        // The wing axis times the sine (1), the pitch setting (0.05) and the speed (3).
        AssertThat(forces.Torque.IsEqualApprox(new Vector3(0f, 0f, -0.15f))).IsTrue();
    }

    [TestCase]
    public static void ThePhaseShiftsWhereTheFlutterStarts()
    {
        var twistOnly = Defaults with { FlutterPitch = 0f };
        var late = FlutterPhysics.Forces(Falling, Normal, 0f, MathF.PI / 10f, 0f, twistOnly, NoNoise);

        AssertThat(late.Torque.IsEqualApprox(new Vector3(0.3f, 0f, 0f))).IsTrue();
    }

    [TestCase]
    public static void TheNoiseRangesAndPhaseRangeAreTheOnesTheCardHasAlwaysUsed()
    {
        AssertThat(FlutterPhysics.ForceNoise).IsEqual(0.05f);
        AssertThat(FlutterPhysics.FlutterNoise).IsEqual(0.2f);
        AssertThat(FlutterPhysics.PhaseRange).IsEqualApprox(MathF.PI * 2f, 1e-5f);
    }
}
