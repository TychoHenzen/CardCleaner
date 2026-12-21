using System;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     Where the hand's items lie and where one set down goes, seen from an eye 1.8 m up on the player's axis (#692):
///     1.5 m along the view while that is clear of the player's body, and further out along their heading once a
///     downward look puts it under them.
/// </summary>
[TestSuite]
public class HandPosesTest
{
    private const float PutDownDistance = 1.5f;
    private const float Reach = 0.4f;
    private const float Exact = 0.0001f;
    private static readonly Vector3 EyeAt = new(5f, 1.8f, 9f);
    private static readonly Vector3 BoxOffset = new(0.5f, -0.4f, -1.2f);

    [TestCase]
    public static void ALevelLookSetsTheItemDownAtThePutDownDistance()
    {
        var eye = Looking(0f, 0f);

        var at = HandPoses.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(at.DistanceTo(EyeAt + Vector3.Right * PutDownDistance)).IsLess(Exact);
    }

    [TestCase(-45f)]
    [TestCase(45f)]
    [TestCase(-20f)]
    public static void ALookThatLeavesRoomKeepsThePointOnTheView(float pitch)
    {
        var eye = Looking(0f, pitch);

        var at = HandPoses.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(at.DistanceTo(eye.Origin - eye.Basis.Z * PutDownDistance)).IsLess(Exact);
    }

    // At 80 degrees down the view puts the point 0.26 m from the player's axis, inside their 0.5 m body.
    [TestCase]
    public static void ALookAtTheFeetMovesTheItemOutPastTheBodyAndKeepsItsHeight()
    {
        var eye = Looking(0f, -80f);
        var onTheView = eye.Origin - eye.Basis.Z * PutDownDistance;

        var at = HandPoses.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(onTheView.X - EyeAt.X).IsLess(HandPoses.PlayerRadius);
        AssertFloat(at.X - EyeAt.X - Reach).IsEqualApprox(HandPoses.PlayerRadius + HandPoses.PlayerClearance, Exact);
        AssertFloat(at.Y).IsEqualApprox(onTheView.Y, Exact);
        AssertFloat(at.Z).IsEqualApprox(onTheView.Z, Exact);
    }

    [TestCase]
    public static void AnItemThatReachesFurtherBackIsSetDownFurtherOut()
    {
        var eye = Looking(0f, -80f);

        var near = HandPoses.SetDownPoint(eye, PutDownDistance, Reach);
        var far = HandPoses.SetDownPoint(eye, PutDownDistance, Reach + 0.3f);

        AssertFloat(far.X - near.X).IsEqualApprox(0.3f, Exact);
    }

    // The point moves along the player's heading, not along the view or the world axes.
    [TestCase(30f)]
    [TestCase(-120f)]
    public static void TheItemMovesOutAlongTheHeading(float yawDegrees)
    {
        var eye = Looking(yawDegrees, -80f);
        var onTheView = eye.Origin - eye.Basis.Z * PutDownDistance;

        var at = HandPoses.SetDownPoint(eye, PutDownDistance, Reach);

        var heading = HandPoses.HeadingOf(eye);
        AssertFloat(heading.Y).IsEqualApprox(0f, Exact);
        AssertThat(heading.Dot(Vector3.Right.Rotated(Vector3.Up, Radians(yawDegrees)))).IsGreater(0.9999f);
        var ahead = (at - eye.Origin).Dot(heading);
        AssertFloat(ahead).IsEqualApprox(HandPoses.PlayerRadius + HandPoses.PlayerClearance + Reach, Exact);
        AssertFloat(at.Y).IsEqualApprox(onTheView.Y, Exact);
        var sideways = (at - onTheView) - heading * (at - onTheView).Dot(heading);
        AssertThat(sideways.Length()).IsLess(Exact);
    }

    // The pile's point shares the move: its rim stays 0.8 m from the eye's line down however far down the view goes.
    [TestCase]
    public static void APileLooksDownStillKeepsItsRimEightyCentimetresFromTheEyesLineDown()
    {
        const int count = 150;
        var eye = Looking(0f, -80f);

        var at = HandPoses.PileSetDownPoint(eye, count, PutDownDistance);

        AssertFloat(at.X - EyeAt.X).IsEqualApprox(CardBundleRules.PileRadius(count) + 0.8f, Exact);
        var level = HandPoses.PileSetDownPoint(Looking(0f, 0f), count, PutDownDistance);
        AssertThat(level.DistanceTo(EyeAt + Vector3.Right * PutDownDistance)).IsLess(Exact);
    }

    // A wide pile looking level and any pile looking down at the floor go down further out along the heading, never
    // lower than the view would put them.
    [TestCase(1000, 0f)]
    [TestCase(150, -48f)]
    [TestCase(1000, -48f)]
    [TestCase(150, -85f)]
    public static void APileSetDownHasItsRimClearOfThePlayer(int count, float pitch)
    {
        var eye = Looking(30f, pitch);

        var at = HandPoses.PileSetDownPoint(eye, count, PutDownDistance);

        var flat = new Vector2(at.X - EyeAt.X, at.Z - EyeAt.Z);
        AssertThat(flat.Length() - CardBundleRules.PileRadius(count)).IsGreater(HandPoses.PlayerRadius);
        var heading = HandPoses.HeadingOf(eye);
        AssertThat(flat.Normalized().Dot(new Vector2(heading.X, heading.Z))).IsGreater(0.999f);
        AssertFloat(at.Y).IsEqualApprox(eye.Origin.Y - eye.Basis.Z.Y * PutDownDistance, 0.001f);
    }

    // Level, straight ahead and low: the top of the mound well below the middle of the view (where the crosshair aims)
    // and above its bottom edge, and its near rim in front of the eye. A bigger pile is carried further out and lower.
    [TestCase(101)]
    [TestCase(150)]
    [TestCase(1000)]
    public static void APileIsCarriedLevelAndLowInTheView(int count)
    {
        var pose = HandPoses.PileHoldPose(count);

        AssertBool(pose.Basis.IsEqualApprox(Basis.Identity)).IsTrue();
        AssertThat(pose.Origin.X).IsEqual(0f);
        var top = pose.Origin + Vector3.Up * CardBundleRules.PileHeight(count);
        var below = MathF.Atan2(-top.Y, -top.Z) * 180f / MathF.PI;
        // Within the 75 degree camera's lower half, 5 degrees clear of its edge.
        AssertThat(below).IsBetween(15f, 32.5f);
        AssertThat(pose.Origin.Z + CardBundleRules.PileRadius(count)).IsLess(-0.3f);
    }

    [TestCase]
    public static void ABiggerPileIsCarriedFurtherOutAndLower()
    {
        var small = HandPoses.PileHoldPose(101).Origin;
        var big = HandPoses.PileHoldPose(1000).Origin;

        AssertThat(big.Z).IsLess(small.Z);
        AssertThat(big.Y).IsLess(small.Y);
    }

    [TestCase]
    public static void APileACarriedBoxAndACardEachLieWhereTheirKindDoes()
    {
        var fan = new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f));

        AssertThat(HandPoses.PoseOf(new HeldItem(HeldKind.Pile, 150), fan, BoxOffset))
            .IsEqual(HandPoses.PileHoldPose(150));
        foreach (var box in new[] { HeldKind.BoosterBox, HeldKind.CardboardBox })
            AssertThat(HandPoses.PoseOf(new HeldItem(box), fan, BoxOffset))
                .IsEqual(new Transform3D(Basis.Identity, BoxOffset));
        foreach (var loose in new[] { HeldKind.Card, HeldKind.Booster })
            AssertThat(HandPoses.PoseOf(new HeldItem(loose), fan, BoxOffset)).IsEqual(fan);
    }

    [TestCase]
    public static void TheRaisedItemStandsOutAlongItsOwnLean()
    {
        var facing = new Basis(Vector3.Right, MathF.PI / 2f);
        var upright = new Transform3D(facing, new Vector3(0f, 0f, -1f));
        var leaned = new Transform3D(new Basis(Vector3.Back, -MathF.PI / 6f) * facing, new Vector3(0f, 0f, -1f));

        AssertThat(HandPoses.Raised(upright, facing, 0.1f).Origin.DistanceTo(new Vector3(0f, 0.1f, -1f)))
            .IsLess(Exact);
        var lean = new Vector3(0.05f, 0.1f * MathF.Cos(MathF.PI / 6f), -1f);
        AssertThat(HandPoses.Raised(leaned, facing, 0.1f).Origin.DistanceTo(lean)).IsLess(Exact);
    }

    [TestCase]
    public static void ASlabSpansTheHeightsAndAnItemThatDrawsNothingReachesNowhere()
    {
        AssertThat(HandPoses.SlabOf([-0.002f, 0.001f, 0.0055f, -0.001f])).IsEqual(new HeldSlab(0.002f, 0.0055f));
        AssertThat(HandPoses.SlabOf([])).IsEqual(new HeldSlab(0f, 0f));
    }

    [TestCase]
    public static void ACardIsLetGoFromTheEyeOrFromTheDropLineThroughIt()
    {
        var eye = Looking(0f, 0f);
        var card = new Vector3(6f, 1.5f, 9f);

        AssertThat(HandPoses.ReleaseFrom(false, card, eye, 1f)).IsEqual(EyeAt);
        AssertThat(HandPoses.ReleaseFrom(true, card, eye, 1f)).IsEqual(card + eye.Basis.Z);
    }

    [TestCase]
    public static void CardsLaidForADropStackUpInFrontOfTheEyeFacingBack()
    {
        var eye = new Transform3D(Basis.Identity, EyeAt);

        var first = HandPoses.DropPose(eye, 1f, 0, 0.005f);
        var third = HandPoses.DropPose(eye, 1f, 2, 0.005f);

        AssertThat(first.Origin.DistanceTo(EyeAt + new Vector3(0f, 0f, -1f))).IsLess(Exact);
        AssertFloat(third.Origin.Y - first.Origin.Y).IsEqualApprox(0.01f, Exact);
        // Turned back along the view: an eye looking along -Z gets a card with no turn at all.
        AssertThat(first.Basis.Z.DistanceTo(Vector3.Back)).IsLess(Exact);
    }

    [TestCase]
    public static void TheFanRaisesOnlyTheTopItemAlongItsOwnLean()
    {
        var fan = new CardFan(HandPoses.FanCenter, HandPoses.FanRadius, HandPoses.FanSpreadDegrees,
            HandPoses.FanFillCount, 0f);
        HeldSlab[] slabs = [new(0.001f, 0.005f), new(0.001f, 0.005f), new(0.002f, 0.004f)];
        var depths = HandStackDepth.Of(slabs, HandPoses.FanGap);

        var flat = HandPoses.FanPoses(fan, slabs, HandPoses.FanGap, 0f);
        var raised = HandPoses.FanPoses(fan, slabs, HandPoses.FanGap, HandPoses.FrontRaise);

        AssertThat(flat.Length).IsEqual(3);
        for (var i = 0; i < flat.Length; i++)
            AssertThat(flat[i].IsEqualApprox(fan.Pose(i, flat.Length, depths[i]))).IsTrue();
        AssertThat(raised[0]).IsEqual(flat[0]);
        AssertThat(raised[1]).IsEqual(flat[1]);
        // The top item leans right of the middle, so it moves up its own tilted up axis, not straight up.
        var lift = raised[2].Origin - flat[2].Origin;
        AssertFloat(lift.Length()).IsEqualApprox(HandPoses.FrontRaise, Exact);
        AssertThat(lift.X).IsGreater(0f);
        AssertFloat(lift.Z).IsEqualApprox(0f, Exact);
    }

    [TestCase]
    public static void AnEmptyHandHasNoFanPoses()
    {
        var fan = new CardFan(HandPoses.FanCenter, HandPoses.FanRadius, HandPoses.FanSpreadDegrees,
            HandPoses.FanFillCount, 0f);

        AssertThat(HandPoses.FanPoses(fan, [], HandPoses.FanGap, HandPoses.FrontRaise).Length).IsEqual(0);
    }

    private static float Radians(float degrees) => degrees * MathF.PI / 180f;

    // An eye at EyeAt that looks along +X at yaw 0 and turns left by a positive yaw, tilted pitch degrees (down is
    // negative), the way the player's camera is.
    private static Transform3D Looking(float yawDegrees, float pitchDegrees)
    {
        var yaw = new Basis(Vector3.Up, Radians(yawDegrees - 90f));
        var pitch = new Basis(Vector3.Right, Radians(pitchDegrees));
        return new Transform3D(yaw * pitch, EyeAt);
    }
}
