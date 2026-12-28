using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The angles of a camera direction and the aim that learns its gain from the turns it causes.</summary>
[TestSuite]
public class ViewAimTest
{
    private static readonly Vector2 Small = new(0.01f, 0.01f);

    [TestCase]
    public void YawAndPitchFollowTheCameraConvention()
    {
        AssertBool(Near(ViewMath.YawPitch(Vector3.Forward), new Vector2(0, 0))).IsTrue();
        AssertBool(Near(ViewMath.YawPitch(Vector3.Left), new Vector2(90, 0))).IsTrue();
        AssertBool(Near(ViewMath.YawPitch(new Vector3(0, 1, -1)), new Vector2(0, 45))).IsTrue();
        AssertFloat(ViewMath.AngleDelta(170, -170)).IsEqualApprox(20, 0.001f);
        AssertFloat(ViewMath.AngleDelta(-170, 170)).IsEqualApprox(-20, 0.001f);
        AssertFloat(ViewMath.AngleDelta(0, 180)).IsEqualApprox(-180, 0.001f);
    }

    [TestCase]
    public void AimLearnsTheGainFromMeasuredTurns()
    {
        var aim = ViewAims.Create(Substitute.For<IAimRig>(), new FakeClock(), Substitute.For<IPointer>());
        aim.Learn(new Vector2(100, 50), new Vector2(-20, 5));

        AssertBool(aim.Gain.IsEqualApprox(new Vector2(-0.2f, 0.1f))).IsTrue();
        AssertBool(Near(aim.PixelsFor(new Vector2(10, 1)), new Vector2(-50, 10))).IsTrue();
        AssertBool(Near(aim.PixelsFor(new Vector2(1000, 1000)), new Vector2(-400, 400))).IsTrue();

        aim.Learn(new Vector2(0.2f, 30), new Vector2(5, 0));
        AssertBool(aim.Gain.IsEqualApprox(new Vector2(-0.2f, 0.1f))).IsTrue();
    }

    [TestCase]
    public async Task AimTurnsUntilWithinToleranceWithTheMeasuredGain()
    {
        var rig = new TurningRig(-0.25f);
        var aim = ViewAims.Create(rig, new FakeClock(), rig.Mouse);

        var (reached, limited) = await aim.Aim(90, null, 1f);

        AssertBool(limited).IsFalse();
        AssertFloat(reached.X).IsEqualApprox(90, 1f);
        AssertFloat(aim.Gain.X).IsEqualApprox(-0.25f, 0.001f);
    }

    [TestCase]
    public async Task AViewThatDoesNotMoveFailsAndOneStuckInPitchIsReportedLimited()
    {
        var frozen = new TurningRig(0f);
        var aim = ViewAims.Create(frozen, new FakeClock(), frozen.Mouse);
        AutomationException? thrown = null;
        try
        {
            await aim.Aim(90, null, 1f);
        }
        catch (AutomationException e)
        {
            thrown = e;
        }

        var stuck = new TurningRig(-0.25f) { PitchFrozen = true };
        var (_, limited) = await ViewAims.Create(stuck, new FakeClock(), stuck.Mouse).Aim(10, 40, 1f);

        AssertThat(thrown?.Message).Contains("the view did not move");
        AssertBool(limited).IsTrue();
    }

    [TestCase]
    public void WithoutACameraTheAnglesFail()
    {
        var rig = Substitute.For<IAimRig>();
        rig.CameraForward.Returns((Vector3?)null);
        var aim = ViewAims.Create(rig, new FakeClock(), Substitute.For<IPointer>());
        AutomationException? thrown = null;
        try
        {
            _ = aim.Angles;
        }
        catch (AutomationException e)
        {
            thrown = e;
        }

        AssertThat(thrown?.Message).IsEqual("no current 3D camera");
    }

    private static bool Near(Vector2 a, Vector2 b) => (a - b).Abs() <= Small;
}
