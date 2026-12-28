using System;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A camera that turns by a fixed number of degrees per pixel of relative motion, on both axes.</summary>
internal sealed class TurningRig : IAimRig
{
    private float _yaw;
    private float _pitch;

    public TurningRig(float degreesPerPixel)
    {
        Mouse = Substitute.For<IPointer>();
        Mouse.When(m => m.Relative(Arg.Any<Vector2>())).Do(call =>
        {
            var pixels = call.Arg<Vector2>();
            _yaw += pixels.X * degreesPerPixel;
            if (!PitchFrozen)
                _pitch += pixels.Y * degreesPerPixel;
        });
    }

    public IPointer Mouse { get; }
    public bool PitchFrozen { get; init; }

    public Vector3? CameraForward
    {
        get
        {
            var yaw = _yaw * MathF.PI / 180f;
            var pitch = _pitch * MathF.PI / 180f;
            return new Vector3(-MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch),
                -MathF.Cos(yaw) * MathF.Cos(pitch));
        }
    }
}
