using System;
using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class CardBlockPlanTest
{
    [TestCase]
    public static void TheCardBackCoversTheTopFaceOfTheBlock()
    {
        AssertThat(CardBlockPlan.BackSize(new Vector3(0.32f, 0.1f, 0.45f))).IsEqual(new Vector2(0.32f, 0.45f));
    }

    [TestCase]
    public static void TheCardBackLiesJustAboveTheTopFace()
    {
        var at = new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f));

        var pose = CardBlockPlan.BackPose(at, new Vector3(0.32f, 0.1f, 0.45f));

        AssertThat(pose.Origin.X).IsEqualApprox(1f, 1e-6f);
        AssertThat(pose.Origin.Y).IsEqualApprox(2.0505f, 1e-5f);
        AssertThat(pose.Origin.Z).IsEqualApprox(3f, 1e-6f);
    }

    [TestCase]
    public static void TheCardBackTurnsWithTheBlock()
    {
        var at = new Transform3D(new Basis(Vector3.Forward, MathF.PI / 2f), Vector3.Zero);

        var pose = CardBlockPlan.BackPose(at, new Vector3(0.32f, 0.1f, 0.45f));

        // Turned a quarter about the forward axis, the block's up lies along X, so the lift leaves Y alone.
        AssertThat(pose.Origin.Length()).IsEqualApprox(0.0505f, 1e-5f);
        AssertThat(pose.Origin.Y).IsLess(0.001f);
    }
}
