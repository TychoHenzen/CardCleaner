using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     Math for the live picture inside an open doorway. The doorway's camera stands where the viewer's camera will
///     stand once it has stepped through (<see cref="PortalTransform.Map" />, the same mapping as the teleport), so the
///     picture is the one the viewer sees after crossing. Its near plane is pushed out to the far side's opening, so
///     whatever stands between that camera and the opening, such as a wall behind the far marker, is cut away.
/// </summary>
public static class PortalView
{
    // Keeps the near plane a centimetre short of the opening, so the floor and walls at the far side's threshold
    // are never cut by rounding.
    private const float NearMargin = 0.01f;

    /// <summary>The opening's corners in world space at the far side, where the doorway's camera looks through.</summary>
    public static Vector3[] ExitCorners(DoorwayOpening opening, Transform3D entry, Transform3D exit)
    {
        return opening.Corners().Select(corner => PortalTransform.MapPoint(entry * corner, entry, exit)).ToArray();
    }

    /// <summary>
    ///     The near clip distance for the doorway's camera: the depth of the opening's nearest corner along the
    ///     camera's view, a centimetre short, and never below <paramref name="minimum" />. Depth is linear over the
    ///     opening, so everything seen through it lies at least that deep, and whatever is nearer stands on the
    ///     camera's side of the far opening, where the viewer cannot see it.
    /// </summary>
    public static float NearPlane(Transform3D camera, IEnumerable<Vector3> exitCorners, float minimum)
    {
        var forward = -camera.Basis.Z.Normalized();
        var nearest = exitCorners.Min(corner => (corner - camera.Origin).Dot(forward));
        return CoreMath.Max(nearest - NearMargin, minimum);
    }

    /// <summary>
    ///     True when an eye at <paramref name="eye" /> could see the opening: it stands on the room side of the
    ///     doorway (local +Z), and no plane of its <paramref name="frustum" /> has every corner outside. Godot's
    ///     frustum planes face outward, so a corner outside a plane is over it. A false answer is always right; a
    ///     true one may still miss the screen, which only costs a render.
    /// </summary>
    public static bool CanSee(Transform3D doorway, Vector3 eye, IEnumerable<Plane> frustum, Vector3[] corners)
    {
        if ((doorway.AffineInverse() * eye).Z <= 0f)
            return false;

        return !frustum.Any(plane => corners.All(plane.IsPointOver));
    }
}
