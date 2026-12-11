using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     Math for the live picture in an open doorway. Its camera stands where the viewer's camera will stand after
///     crossing (<see cref="DoorwayPassage.Carry" />), and its near plane sits at the far opening, so whatever stands
///     between that camera and the opening, such as a wall behind the far marker, is cut away.
/// </summary>
public static class PortalView
{
    // A centimetre short of the opening, so the far side's threshold is never cut by rounding.
    private const float NearMargin = 0.01f;

    /// <summary>
    ///     The near clip distance for the doorway's camera: the depth of the far opening's nearest corner along the
    ///     camera's view, a centimetre short, and never below <paramref name="minimum" />. Depth is linear over the
    ///     opening, so everything seen through it lies at least that deep; anything nearer is on the camera's side.
    /// </summary>
    public static float NearPlane(Transform3D camera, IEnumerable<Vector3> exitCorners, float minimum)
    {
        var forward = -camera.Basis.Z.Normalized();
        var nearest = exitCorners.Min(corner => (corner - camera.Origin).Dot(forward));
        return CoreMath.Max(nearest - NearMargin, minimum);
    }

    /// <summary>
    ///     True when an eye at <paramref name="eye" /> could see the opening: it stands in front of the doorway, and no
    ///     plane of its <paramref name="frustum" /> (Godot's face outward) has every corner outside. A false answer is
    ///     always right; a true one may still miss the screen, which only costs a render.
    /// </summary>
    public static bool CanSee(DoorwayPassage passage, Vector3 eye, IEnumerable<Plane> frustum)
    {
        if (!passage.IsInFront(eye))
            return false;

        var corners = passage.EntryCorners();
        return !frustum.Any(plane => corners.All(plane.IsPointOver));
    }
}
