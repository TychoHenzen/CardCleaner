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

    // A card falling at 3 m/s with its face slanted by the given angle from flat. Its normal leans toward +X, so its
    // lower edge is on the +X side. Flipping the card turns the normal over.
    private static Vector3 SlantedNormal(float degrees, bool flipped = false)
    {
        var radians = degrees * MathF.PI / 180f;
        var normal = new Vector3(MathF.Sin(radians), MathF.Cos(radians), 0f);
        return flipped ? -normal : normal;
    }

    [TestCase]
    public static void ASlantedCardIsLiftedLevelTowardItsLowerEdgeWhicheverSideFacesUp()
    {
        foreach (var flipped in new[] { false, true })
        {
            var forces = FlutterPhysics.Forces(Falling, SlantedNormal(45f, flipped), 0f, 0f, 0f, Defaults, NoNoise);

            // 0.5 * 1 * 0.2 * 3 * 3 = 0.9, all of it level and toward +X: it neither speeds up nor slows the fall.
            AssertThat(forces.Lift.IsEqualApprox(new Vector3(0.9f, 0f, 0f))).IsTrue();
        }
    }

    [TestCase]
    public static void ACardFallingEdgeOnGetsNoLift()
    {
        var forces = FlutterPhysics.Forces(Falling, Normal, 0f, 0f, 0f, Defaults, NoNoise);

        AssertThat(forces.Lift.Length()).IsEqualApprox(0f, 1e-5f);
    }

    [TestCase]
    public static void ACardFallingFlatGetsNoLift()
    {
        var forces = FlutterPhysics.Forces(Falling, Vector3.Up, 0f, 0f, 0f, Defaults, NoNoise);

        AssertThat(forces.Lift.Length()).IsEqualApprox(0f, 1e-5f);
    }

    [TestCase]
    public static void ABarelySlantedCardIsLiftedHalfAsHardAsOneSlantedFortyFiveDegrees()
    {
        var steep = FlutterPhysics.Forces(Falling, SlantedNormal(45f), 0f, 0f, 0f, Defaults, NoNoise);
        var shallow = FlutterPhysics.Forces(Falling, SlantedNormal(15f), 0f, 0f, 0f, Defaults, NoNoise);

        AssertThat(shallow.Lift.Length()).IsEqualApprox(steep.Lift.Length() / 2f, 1e-4f);
        AssertThat(shallow.Lift.Normalized().IsEqualApprox(Vector3.Right)).IsTrue();
    }

    [TestCase]
    public static void LiftIsAtRightAnglesToTheMotionOfAThrownCard()
    {
        var thrown = new Vector3(2f, -2f, 0f);
        var forces = FlutterPhysics.Forces(thrown, Normal, 0f, 0f, 0f, Defaults, NoNoise);

        // The face points straight ahead, so the lift bends the path toward straight down (back and down).
        AssertThat(forces.Lift.Dot(thrown)).IsEqualApprox(0f, 1e-4f);
        AssertThat(forces.Lift.X).IsLess(0f);
        AssertThat(forces.Lift.Y).IsLess(0f);
    }

    [TestCase]
    public static void LiftScalesWithItsNoise()
    {
        var plain = FlutterPhysics.Forces(Falling, SlantedNormal(45f), 0f, 0f, 0f, Defaults, NoNoise);
        var noisy = FlutterPhysics.Forces(Falling, SlantedNormal(45f), 0f, 0f, 0f, Defaults,
            new FlutterNoise(0f, 0.04f, 0f, 0f));

        AssertThat(noisy.Lift.IsEqualApprox(plain.Lift * 1.04f)).IsTrue();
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
