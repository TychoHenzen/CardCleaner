using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Components;
using Godot;

namespace CardCleaner.Tests.Features.Hand.Components;

/// <summary>
///     Where Q sets an item or a pile down, seen from an eye 1.8 m up on the player's axis (#692): 1.5 m along the
///     view while that is clear of the player's body, and further out along their heading once a downward look puts
///     it under them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandLayoutSetDownPointTest
{
    private const float PutDownDistance = 1.5f;
    private const float Reach = 0.4f;
    private const float Exact = 0.0001f;
    private static readonly Vector3 EyeAt = new(5f, 1.8f, 9f);

    [TestCase]
    public void ALevelLookSetsTheItemDownAtThePutDownDistance()
    {
        var eye = Looking(0f, 0f);

        var at = HandLayout.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(at.DistanceTo(EyeAt + Vector3.Right * PutDownDistance)).IsLess(Exact);
    }

    [TestCase(-45f)]
    [TestCase(45f)]
    [TestCase(-20f)]
    public void ALookThatLeavesRoomKeepsThePointOnTheView(float pitch)
    {
        var eye = Looking(0f, pitch);

        var at = HandLayout.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(at.DistanceTo(eye.Origin - eye.Basis.Z * PutDownDistance)).IsLess(Exact);
    }

    // At 80 degrees down the view puts the point 0.26 m from the player's axis, inside their 0.5 m body.
    [TestCase]
    public void ALookAtTheFeetMovesTheItemOutPastTheBodyAndKeepsItsHeight()
    {
        var eye = Looking(0f, -80f);
        var onTheView = eye.Origin - eye.Basis.Z * PutDownDistance;

        var at = HandLayout.SetDownPoint(eye, PutDownDistance, Reach);

        AssertThat(onTheView.X - EyeAt.X).IsLess(HandLayout.PlayerRadius);
        AssertFloat(at.X - EyeAt.X - Reach).IsEqualApprox(HandLayout.PlayerRadius + HandLayout.PlayerClearance, Exact);
        AssertFloat(at.Y).IsEqualApprox(onTheView.Y, Exact);
        AssertFloat(at.Z).IsEqualApprox(onTheView.Z, Exact);
    }

    [TestCase]
    public void AnItemThatReachesFurtherBackIsSetDownFurtherOut()
    {
        var eye = Looking(0f, -80f);

        var near = HandLayout.SetDownPoint(eye, PutDownDistance, Reach);
        var far = HandLayout.SetDownPoint(eye, PutDownDistance, Reach + 0.3f);

        AssertFloat(far.X - near.X).IsEqualApprox(0.3f, Exact);
    }

    // The point moves along the player's heading, not along the view or the world axes.
    [TestCase(30f)]
    [TestCase(-120f)]
    public void TheItemMovesOutAlongTheHeading(float yawDegrees)
    {
        var eye = Looking(yawDegrees, -80f);
        var onTheView = eye.Origin - eye.Basis.Z * PutDownDistance;

        var at = HandLayout.SetDownPoint(eye, PutDownDistance, Reach);

        var heading = HandLayout.HeadingOf(eye);
        AssertFloat(heading.Y).IsEqualApprox(0f, Exact);
        AssertThat(heading.Dot(Vector3.Right.Rotated(Vector3.Up, Mathf.DegToRad(yawDegrees)))).IsGreater(0.9999f);
        var ahead = (at - eye.Origin).Dot(heading);
        AssertFloat(ahead).IsEqualApprox(HandLayout.PlayerRadius + HandLayout.PlayerClearance + Reach, Exact);
        AssertFloat(at.Y).IsEqualApprox(onTheView.Y, Exact);
        var sideways = (at - onTheView) - heading * (at - onTheView).Dot(heading);
        AssertThat(sideways.Length()).IsLess(Exact);
    }

    // The pile's point shares the move: its rim stays 0.8 m from the eye's line down however far down the view goes.
    [TestCase]
    public void APileLooksDownStillKeepsItsRimEightyCentimetresFromTheEyesLineDown()
    {
        const int count = 150;
        var eye = Looking(0f, -80f);

        var at = HandLayout.PileSetDownPoint(eye, count, PutDownDistance);

        AssertFloat(at.X - EyeAt.X).IsEqualApprox(CardBundleRules.PileRadius(count) + 0.8f, Exact);
        var level = HandLayout.PileSetDownPoint(Looking(0f, 0f), count, PutDownDistance);
        AssertThat(level.DistanceTo(EyeAt + Vector3.Right * PutDownDistance)).IsLess(Exact);
    }

    // An eye at EyeAt that looks along +X at yaw 0 and turns left by a positive yaw, tilted pitch degrees (down is
    // negative), the way the player's camera is.
    private static Transform3D Looking(float yawDegrees, float pitchDegrees)
    {
        var yaw = new Basis(Vector3.Up, Mathf.DegToRad(yawDegrees - 90f));
        var pitch = new Basis(Vector3.Right, Mathf.DegToRad(pitchDegrees));
        return new Transform3D(yaw * pitch, EyeAt);
    }
}
