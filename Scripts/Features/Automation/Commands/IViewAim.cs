using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine's reading of where the camera looks.</summary>
public interface IAimRig
{
    /// <summary>The forward direction of the current 3D camera, or null when there is none.</summary>
    Vector3? CameraForward { get; }
}

/// <summary>
///     Turns the active camera to a yaw and pitch by sending relative mouse motion, the way a player would, and
///     measuring what each motion did. The degrees-per-pixel gain is learned from the camera's response, so mouse
///     sensitivity and inverted Y need no special case.
/// </summary>
public interface IViewAim
{
    /// <summary>Degrees of yaw (X) and pitch (Y) per pixel of motion, as last measured.</summary>
    Vector2 Gain { get; }

    /// <summary>The camera's yaw and pitch now, in degrees.</summary>
    Vector2 Angles { get; }

    /// <summary>The motion that should turn the view by <paramref name="degrees" />, capped to one step.</summary>
    Vector2 PixelsFor(Vector2 degrees);

    /// <summary>Learns the gain from one motion and the turn it caused; ignores motions too small to measure.</summary>
    void Learn(Vector2 pixels, Vector2 turned);

    /// <summary>
    ///     Aims at the wanted yaw and pitch, in degrees. A null <paramref name="wantedPitch" /> keeps the current
    ///     pitch. Returns the angles reached and whether pitch hit the game's limit before reaching the target.
    /// </summary>
    Task<(Vector2 Reached, bool PitchLimited)> Aim(float wantedYaw, float? wantedPitch, float tolerance);
}

public static class ViewAims
{
    public static IViewAim Create(IAimRig rig, IFrameClock clock, IPointer mouse) =>
        new ViewAimModel(rig, clock, mouse);
}
