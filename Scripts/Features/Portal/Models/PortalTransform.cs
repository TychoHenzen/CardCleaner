using CardCleaner.Scripts.Core.Numerics;

using Godot;
namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     Teleport math for a doorway whose two sides are a pair of markers. Only the offset from the entry
///     marker and the yaw difference between the markers are carried over, so the player keeps their
///     position relative to the doorway and walks on in the same direction relative to it. Pitch is not
///     touched: it lives on the player's head, not on the body.
/// </summary>
public static class PortalTransform
{
    /// <summary>The player's body transform on the far side of the doorway.</summary>
    public static Transform3D Map(Transform3D player, Transform3D entry, Transform3D exit)
    {
        return new Transform3D(YawBetween(entry, exit) * player.Basis, MapPoint(player.Origin, entry, exit));
    }

    /// <summary>A point on the near side of the doorway, carried to the far side the way the player is.</summary>
    public static Vector3 MapPoint(Vector3 point, Transform3D entry, Transform3D exit)
    {
        return exit.Origin + YawBetween(entry, exit) * (point - entry.Origin);
    }

    /// <summary>Velocity after the teleport: rotated by the same yaw as the body.</summary>
    public static Vector3 MapVelocity(Vector3 velocity, Transform3D entry, Transform3D exit)
    {
        return YawBetween(entry, exit) * velocity;
    }

    /// <summary>
    ///     True once the viewer's eye (<paramref name="eye" />, a camera's position, not the body's centre) has
    ///     reached the doorway's plane inside its <paramref name="opening" />, which faces local +Z. In that plane the
    ///     wall around the opening is seen edge-on, so none of it is on screen when the viewer is moved to the far
    ///     side, whatever the viewer's offset, turn or screen shape.
    /// </summary>
    public static bool HasCrossed(Transform3D doorway, Vector3 eye, DoorwayOpening opening)
    {
        var local = doorway.AffineInverse() * eye;
        return local.Z <= 0f
               && CoreMath.Abs(local.X) <= opening.HalfWidth
               && local.Y >= opening.Bottom && local.Y <= opening.Top;
    }

    /// <summary>
    ///     Landing spots to try, in order: the mapped spot, then the same spot raised in
    ///     <paramref name="step" /> increments. The caller keeps the first one that is clear of geometry.
    /// </summary>
    public static Vector3 Candidate(Vector3 landing, int attempt, float step)
    {
        return landing + Vector3.Up * (attempt * step);
    }

    private static Basis YawBetween(Transform3D entry, Transform3D exit)
    {
        return Basis.FromEuler(new Vector3(0f, YawOf(exit) - YawOf(entry), 0f));
    }

    private static float YawOf(Transform3D transform)
    {
        var forward = -transform.Basis.Z;
        return CoreMath.Atan2(-forward.X, -forward.Z);
    }
}
