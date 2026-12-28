using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

internal sealed class ViewAimModel(IAimRig rig, IFrameClock clock, IPointer mouse) : IViewAim
{
    private const float GuessGain = -0.1f;
    private const float MaxStepPixels = 400f;
    private const float MeasurableDegrees = 0.01f;
    private const int MaxSteps = 25;

    private Vector2 _gain = new(GuessGain, GuessGain);

    public Vector2 Gain => _gain;

    public Vector2 Angles =>
        ViewMath.YawPitch(rig.CameraForward ?? throw new AutomationException("no current 3D camera"));

    public Vector2 PixelsFor(Vector2 degrees) => new(
        CoreMath.Clamp(degrees.X / _gain.X, -MaxStepPixels, MaxStepPixels),
        CoreMath.Clamp(degrees.Y / _gain.Y, -MaxStepPixels, MaxStepPixels));

    public void Learn(Vector2 pixels, Vector2 turned)
    {
        if (CoreMath.Abs(pixels.X) >= 1f && CoreMath.Abs(turned.X) > MeasurableDegrees)
            _gain.X = turned.X / pixels.X;
        if (CoreMath.Abs(pixels.Y) >= 1f && CoreMath.Abs(turned.Y) > MeasurableDegrees)
            _gain.Y = turned.Y / pixels.Y;
    }

    public async Task<(Vector2 Reached, bool PitchLimited)> Aim(float wantedYaw, float? wantedPitch, float tolerance)
    {
        var pitchLimited = false;
        for (var step = 0; step < MaxSteps; step++)
        {
            var now = Angles;
            var error = new Vector2(ViewMath.AngleDelta(now.X, wantedYaw),
                pitchLimited || wantedPitch == null ? 0f : wantedPitch.Value - now.Y);
            if (CoreMath.Abs(error.X) <= tolerance && CoreMath.Abs(error.Y) <= tolerance)
                return (now, pitchLimited);
            var pixels = PixelsFor(error);
            mouse.Relative(pixels);
            await FrameWaits.Frames(clock, 2);
            var turned = Turned(now, Angles);
            // Only yaw proves control: pitch may already sit at its limit, which the next line reports instead.
            if (step == 0 && CoreMath.Abs(pixels.X) >= 1f && turned.Length() < MeasurableDegrees)
                throw new AutomationException("the view did not move: player control is off or a UI owns the mouse");
            pitchLimited |= CoreMath.Abs(pixels.Y) >= 1f && CoreMath.Abs(turned.Y) < MeasurableDegrees;
            Learn(pixels, turned);
        }

        return (Angles, pitchLimited);
    }

    private static Vector2 Turned(Vector2 before, Vector2 after) =>
        new(ViewMath.AngleDelta(before.X, after.X), after.Y - before.Y);
}
