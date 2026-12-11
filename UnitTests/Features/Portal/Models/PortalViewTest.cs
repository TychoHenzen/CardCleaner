using System.Linq;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;

namespace CardCleaner.Tests.Features.Portal.Models;

/// <summary>
///     The doorway camera's near plane and the check that skips its render: the near plane cuts away whatever stands
///     between the camera and the far opening but nothing seen through the opening, and a doorway the viewer stands
///     behind or looks away from is not rendered.
/// </summary>
[TestSuite]
public class PortalViewTest
{
    private const float Tolerance = 0.001f;
    private static readonly DoorwayOpening Opening = new(1f, -1.5f, 1.2f);

    private static Transform3D At(Vector3 origin, float yawDegrees, float pitchDegrees = 0f)
    {
        var basis = Basis.FromEuler(new Vector3(Mathf.DegToRad(pitchDegrees), Mathf.DegToRad(yawDegrees), 0f));
        return new Transform3D(basis, origin);
    }

    private static Vector3[] Straight(Transform3D exit)
    {
        return new DoorwayPassage(exit, exit, Opening).ExitCorners();
    }

    private static float Depth(Transform3D camera, Vector3 point)
    {
        return (point - camera.Origin).Dot(-camera.Basis.Z);
    }

    [TestCase]
    public static void ExitCornersAreTheEntryCornersCarriedToTheFarSide()
    {
        var entry = At(new Vector3(12f, 1.5f, -7.9f), 0f);
        var exit = At(new Vector3(56.2f, 1.5f, -0.4f), 0f);

        var corners = new DoorwayPassage(entry, exit, Opening).ExitCorners();

        AssertThat(corners.Length).IsEqual(4);
        AssertBool(corners[0].DistanceTo(new Vector3(55.2f, 0f, -0.4f)) < Tolerance).IsTrue();
        AssertBool(corners[2].DistanceTo(new Vector3(57.2f, 2.7f, -0.4f)) < Tolerance).IsTrue();
    }

    [TestCase]
    public static void NearPlaneSitsJustShortOfTheFarOpeningWhenLookingStraightThrough()
    {
        var exit = At(Vector3.Zero, 0f);
        var camera = At(new Vector3(0f, 0.3f, 2f), 0f);

        var near = PortalView.NearPlane(camera, Straight(exit), 0.05f);

        AssertBool(Mathf.IsEqualApprox(near, 1.99f)).IsTrue();
    }

    [TestCase]
    public static void NearPlaneCutsAWallBetweenTheCameraAndTheFarOpening()
    {
        // The player stands 3 m back from the seam, so the camera lands 0.8 m behind the workshop's south wall,
        // which stands 2.2 m behind the far opening; looking a little down and aside, the wall is still cut.
        var exit = At(Vector3.Zero, 0f);
        var camera = At(new Vector3(0.4f, 0.3f, 3f), 15f, -20f);
        var wallPoint = new Vector3(0f, 0.3f, 2.2f);

        var near = PortalView.NearPlane(camera, Straight(exit), 0.05f);

        AssertBool(Depth(camera, wallPoint) < near).IsTrue();
    }

    [TestCase]
    public static void NothingSeenThroughTheOpeningIsCut()
    {
        var exit = At(Vector3.Zero, 0f);
        var camera = At(new Vector3(0.5f, 0.3f, 1.2f), 30f, -25f);
        var near = PortalView.NearPlane(camera, Straight(exit), 0.05f);

        // Points just beyond the opening, on the lines from the camera through points spread over the opening.
        var throughOpening = from x in new[] { -1f, -0.5f, 0f, 0.5f, 1f }
            from y in new[] { -1.5f, -0.5f, 0.5f, 1.2f }
            select camera.Origin + (new Vector3(x, y, 0f) - camera.Origin) * 1.001f;

        AssertBool(throughOpening.All(point => Depth(camera, point) > near)).IsTrue();
    }

    [TestCase]
    public static void NearPlaneNeverDropsBelowTheMinimum()
    {
        // Standing beside the opening and looking along the wall puts a corner behind the camera.
        var exit = At(Vector3.Zero, 0f);
        var camera = At(new Vector3(0f, 0.3f, 0.3f), 90f);

        var near = PortalView.NearPlane(camera, Straight(exit), 0.05f);

        AssertBool(Mathf.IsEqualApprox(near, 0.05f)).IsTrue();
    }

    [TestCase]
    public static void AViewerInFrontWhoFacesTheOpeningCanSeeIt()
    {
        var doorway = new DoorwayPassage(At(Vector3.Zero, 0f), At(Vector3.Zero, 0f), Opening);
        // Only the frustum's far plane, 100 m ahead of an eye 3 m in front of the doorway.
        Plane[] frustum = [new Plane(new Vector3(0f, 0f, -1f), 97f)];

        AssertBool(PortalView.CanSee(doorway, new Vector3(0f, 0.3f, 3f), frustum)).IsTrue();
    }

    [TestCase]
    public static void AViewerBehindTheDoorwayCannotSeeIt()
    {
        var doorway = new DoorwayPassage(At(Vector3.Zero, 0f), At(Vector3.Zero, 0f), Opening);

        AssertBool(PortalView.CanSee(doorway, new Vector3(0f, 0.3f, -1f), [])).IsFalse();
    }

    [TestCase]
    public static void AViewerLookingAwayCannotSeeTheOpening()
    {
        var doorway = new DoorwayPassage(At(Vector3.Zero, 0f), At(Vector3.Zero, 0f), Opening);
        // Looking along +Z from 3 m out, the near plane faces back toward the doorway: every corner is outside it.
        Plane[] frustum = [new Plane(new Vector3(0f, 0f, -1f), -3.05f)];

        AssertBool(PortalView.CanSee(doorway, new Vector3(0f, 0.3f, 3f), frustum)).IsFalse();
    }
}
