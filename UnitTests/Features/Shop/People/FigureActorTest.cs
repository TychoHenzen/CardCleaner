using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Tests.Features.Shop.People;

[TestSuite]
public class FigureActorTest
{
    private const float Tolerance = 0.001f;
    private const float WalkClipSpeed = 1.6f;
    private const float TurnDegrees = 540f;
    private static readonly FigureClipNames Names = new("idle", "walk", "pick-up", "interact-right", "emote-no");

    private static float Degrees(float yaw) => Mathf.RadToDeg(yaw);

    [TestCase]
    public static void AWalkingBodyTurnsTowardItsWalkAndLoopsWalk()
    {
        var actor = new FigureActor();

        // A full second turns up to 540 degrees, so the body ends facing +X.
        var frame = actor.Follow(Vector3.Zero, 0f, new Vector3(1.6f, 0f, 0f), 1.0, TurnDegrees);

        AssertFloat(Degrees(frame.Yaw!.Value)).IsEqualApprox(-90f, Tolerance);
        AssertFloat(frame.Speed).IsEqualApprox(1.6f, Tolerance);
        AssertThat(actor.Playing).IsEqual(FigureClip.Walk);
        AssertFloat(actor.NextLoop(frame.Speed, WalkClipSpeed)!.Value.SpeedScale).IsEqualApprox(1f, Tolerance);
    }

    [TestCase]
    public static void ATurnTakesTimeAtTheTurnRate()
    {
        var actor = new FigureActor();

        // 90 degrees at 540 degrees a second takes 1/6 s; a tenth of a second turns 54 degrees of it.
        var frame = actor.Follow(Vector3.Zero, 0f, new Vector3(-1.6f, 0f, 0f), 0.1, TurnDegrees);

        AssertFloat(Degrees(frame.Yaw!.Value)).IsEqualApprox(54f, 0.01f);
    }

    [TestCase]
    public static void AStandingBodyTurnsTowardThePointItFaces()
    {
        var actor = new FigureActor();
        actor.FaceToward(new Vector3(0f, 0f, 3f));

        var frame = actor.Follow(Vector3.Zero, 0f, Vector3.Zero, 1.0, TurnDegrees);

        AssertFloat(Degrees(frame.Yaw!.Value)).IsEqualApprox(180f, Tolerance);
        AssertThat(actor.Playing).IsEqual(FigureClip.Idle);
    }

    [TestCase]
    public static void AStandingBodyWithNoPointToFaceDoesNotTurn()
    {
        var actor = new FigureActor();

        AssertBool(actor.Follow(Vector3.Zero, 0.3f, Vector3.Zero, 1.0, TurnDegrees).Yaw.HasValue).IsFalse();
    }

    [TestCase]
    public static void AStandingBodyOnThePointItFacesDoesNotTurn()
    {
        var actor = new FigureActor();
        actor.FaceToward(new Vector3(1f, 0f, 1f));

        AssertBool(actor.Follow(new Vector3(1f, 0f, 1.005f), 0.3f, Vector3.Zero, 1.0, TurnDegrees).Yaw.HasValue)
            .IsFalse();
    }

    [TestCase]
    public static void WalkingForgetsThePointToFace()
    {
        var actor = new FigureActor();
        actor.FaceToward(new Vector3(0f, 0f, 3f));

        actor.Follow(Vector3.Zero, 0f, new Vector3(1.6f, 0f, 0f), 1.0, TurnDegrees);
        var frame = actor.Follow(Vector3.Zero, 0f, Vector3.Zero, 1.0, TurnDegrees);

        AssertBool(frame.Yaw.HasValue).IsFalse();
    }

    [TestCase]
    public static void ALoopClipIsNoAction()
    {
        var actor = new FigureActor();

        AssertBool(actor.TryAct(FigureClip.Walk)).IsFalse();
        AssertBool(actor.TryAct(FigureClip.Idle)).IsFalse();
        AssertThat(actor.Playing).IsEqual(FigureClip.Idle);
    }

    [TestCase]
    public static void AnActionPlaysUntilItsClipEndsThenTheLoopComesBack()
    {
        var actor = new FigureActor();

        AssertBool(actor.TryAct(FigureClip.PickUp)).IsTrue();
        AssertThat(actor.Playing).IsEqual(FigureClip.PickUp);
        AssertBool(actor.EndAction("idle", Names)).IsFalse();
        AssertBool(actor.EndAction("pick-up", Names)).IsTrue();
        AssertThat(actor.Playing).IsEqual(FigureClip.Idle);
        AssertBool(actor.EndAction("pick-up", Names)).IsFalse();
    }

    [TestCase]
    public static void TheLoopWaitsForAnActionToEnd()
    {
        var actor = new FigureActor();
        actor.TryAct(FigureClip.Refuse);

        actor.Follow(Vector3.Zero, 0f, new Vector3(1.6f, 0f, 0f), 0.016, TurnDegrees);

        AssertThat(actor.Playing).IsEqual(FigureClip.Refuse);
        AssertBool(actor.NextLoop(1.6f, WalkClipSpeed).HasValue).IsFalse();
    }

    [TestCase]
    public static void TheWalkLoopRestartsAtWalkingSpeedAndIdleAtZero()
    {
        var actor = new FigureActor();
        AssertFloat(actor.RestartSpeed).IsEqual(0f);

        actor.Follow(Vector3.Zero, 0f, new Vector3(1.6f, 0f, 0f), 0.016, TurnDegrees);

        AssertFloat(actor.RestartSpeed).IsEqual(FigureMotion.WalkingSpeed);
    }

    [TestCase]
    public static void TheWalkClipPlaysAtTheSpeedThatKeepsTheFeetOnTheFloor()
    {
        var actor = new FigureActor();
        actor.Follow(Vector3.Zero, 0f, new Vector3(0.8f, 0f, 0f), 0.016, TurnDegrees);

        var loop = actor.NextLoop(0.8f, WalkClipSpeed)!.Value;

        AssertThat(loop.Clip).IsEqual(FigureClip.Walk);
        AssertFloat(loop.SpeedScale).IsEqualApprox(0.5f, Tolerance);
    }

    [TestCase]
    public static void ANewModelStartsWithNoAction()
    {
        var actor = new FigureActor();
        actor.TryAct(FigureClip.PickUp);

        actor.ClearAction();

        AssertThat(actor.Playing).IsEqual(FigureClip.Idle);
    }
}
