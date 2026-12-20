using System;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class OpeningPartPoseTest
{
    private static readonly Vector3 Tolerance = Vector3.One * 1e-4f;

    private static readonly OpeningPartMotion Flap = new(new Vector3(0f, 0f, 90f), new Vector3(1f, 0f, 0f), 0f, 1f,
        false);

    [TestCase]
    public static void AShutPartLiesAtItsRestPose()
    {
        var rest = new Transform3D(Basis.Identity, new Vector3(0.1f, 0.2f, 0.3f));

        var pose = OpeningPartPose.At(rest, Flap, 0f);

        AssertThat(pose.Origin).IsEqualApprox(rest.Origin, Tolerance);
        AssertThat(pose.Basis.X).IsEqualApprox(Vector3.Right, Tolerance);
    }

    [TestCase]
    public static void AnOpenPartHasTurnedAndMovedByItsFullAmountInItsOwnFrame()
    {
        var rest = new Transform3D(Basis.Identity, new Vector3(0f, 1f, 0f));

        var pose = OpeningPartPose.At(rest, Flap, 1f);

        AssertThat(pose.Origin).IsEqualApprox(new Vector3(1f, 1f, 0f), Tolerance);
        AssertThat(pose.Basis.X).IsEqualApprox(Vector3.Up, Tolerance);
    }

    [TestCase]
    public static void APartMovesOnlyBetweenItsStartAndItsEnd()
    {
        var rest = Transform3D.Identity;
        var late = Flap with { StartAt = 0.5f };

        AssertThat(OpeningPartPose.At(rest, late, 0.5f).Origin).IsEqualApprox(Vector3.Zero, Tolerance);
        AssertThat(OpeningPartPose.At(rest, late, 1f).Origin).IsEqualApprox(new Vector3(1f, 0f, 0f), Tolerance);
        AssertThat(OpeningPartPose.At(rest, late, 0.75f).Origin.X).IsEqualApprox(0.5f, 0.0001f);
    }

    [TestCase]
    public static void ThePartOffsetFollowsItsRestRotation()
    {
        var rest = new Transform3D(Basis.FromEuler(new Vector3(0f, MathF.PI / 2f, 0f)), Vector3.Zero);

        var pose = OpeningPartPose.At(rest, Flap with { RotationDegrees = Vector3.Zero }, 1f);

        // A quarter turn about up takes the part's own right to the world's back.
        AssertThat(pose.Origin).IsEqualApprox(rest.Basis * Vector3.Right, Tolerance);
    }

    [TestCase]
    public static void AVanishingPartShrinksOverTheEndOfItsMotionAndNeverToNothing()
    {
        var vanishing = Flap with { VanishWhenOpen = true };

        var halfway = OpeningPartPose.At(Transform3D.Identity, vanishing, 0.5f);
        var done = OpeningPartPose.At(Transform3D.Identity, vanishing, 1f);

        AssertThat(halfway.Basis.Scale).IsEqualApprox(Vector3.One, Tolerance);
        AssertThat(done.Basis.Scale.X).IsEqualApprox(0.01f, 0.0001f);
        AssertThat(OpeningPartPose.At(Transform3D.Identity, Flap, 1f).Basis.Scale)
            .IsEqualApprox(Vector3.One, Tolerance);
    }
}
