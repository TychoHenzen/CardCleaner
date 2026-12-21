using System;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>Where an item out of an open box goes down and what a body leaving the hand gets back.</summary>
[TestSuite]
public class HeldBodyRulesTest
{
    [TestCase]
    public static void TheSpotIsLookedForAtArmsReachAlongTheView()
    {
        var eye = new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f));

        AssertThat(HeldBodyRules.PutDownRayEnd(eye)).IsEqual(new Vector3(1f, 2f, -1.5f));
    }

    [TestCase]
    public static void AnItemGoesDownJustAboveALevelSurfaceTurnedToTheHeading()
    {
        var spot = HeldBodyRules.PutDownSpot(new Vector3(1f, 0f, 2f), Vector3.Up, MathF.PI / 2f)!.Value;

        AssertThat(spot.Origin.DistanceTo(new Vector3(1f, 0.05f, 2f))).IsLess(0.0001f);
        AssertThat(spot.Basis.Z.DistanceTo(Vector3.Right)).IsLess(0.0001f);
    }

    [TestCase]
    public static void ASurfaceSteeperThanAboutFortyFiveDegreesTakesNothing()
    {
        AssertThat(HeldBodyRules.PutDownSpot(Vector3.Zero, new Vector3(0.8f, 0.6f, 0f), 0f)).IsNull();
        AssertThat(HeldBodyRules.PutDownSpot(Vector3.Zero, new Vector3(0.7f, 0.71f, 0f), 0f)).IsNotNull();
    }

    [TestCase]
    public static void ABodyGetsBackTheCollisionItHadElseTheWorldLayer()
    {
        var had = new CollisionBits(4u, 6u);
        AssertThat(HeldBodyRules.CollisionBack(true, had)).IsEqual(had);
        AssertThat(HeldBodyRules.CollisionBack(false, default)).IsEqual(new CollisionBits(1u, 1u));
    }

    [TestCase]
    public static void ACardReleasedLastFrameFallsOnlyWhileItIsStillInTheWorld()
    {
        AssertBool(HeldBodyRules.StillFalls(true, true)).IsTrue();
        AssertBool(HeldBodyRules.StillFalls(false, false)).IsFalse();
        AssertBool(HeldBodyRules.StillFalls(true, false)).IsFalse();
    }
}
