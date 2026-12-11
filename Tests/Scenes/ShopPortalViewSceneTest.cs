using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The open doorways show the other area live (#685): the backoffice seam shows the workshop's cabinet room, the
/// way back shows the backoffice spot the player lands on, the picture is taken from where the player's eye will be
/// after crossing, so stepping through shows no jump, and an open doorway is a bare opening down to the floor with
/// only a thin glowing edge.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPortalViewSceneTest
{
    private const float Tolerance = 0.05f;

    // The game's window is Godot's default 1152 x 648, a 16:9 screen.
    private const float ScreenAspect = 16f / 9f;

    // A spot in the backoffice 1.5 m in front of the seam, and the same spot half a metre to the east.
    private static readonly Vector3 InFrontOfTheSeam = new(12f, 0.95f, -6.4f);
    private static readonly Vector3 HalfAMetreEast = new(0.5f, 0f, 0f);

    // A workshop-local spot 1.5 m in front of the way back.
    private static readonly Vector3 InFrontOfTheReturn = new(-3.8f, 0.95f, 4.3f);

    private ShopSeamRig _rig = null!;
    private WallSeam _return = null!;
    private Node3D _workshop = null!;
    private Camera3D _eye = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await ShopSeamRig.Create();
        _workshop = _rig.Shop.GetNode<Node3D>("World/Workshop");
        _return = _workshop.GetNode<WallSeam>("ReturnSeam");
        _eye = _rig.Player.GetNode<Camera3D>("Head/Camera3D");
    }

    [AfterTest]
    public static void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public async Task AGlowingSeamShowsNothingThroughIt()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await BoundedWait.ProcessFrames(2);

        AssertBool(View(_rig.Seam).Rendering).IsFalse();
        AssertBool(_rig.Seam.Door!.Visible).IsFalse();
    }

    [TestCase]
    public async Task TheOpenBackofficeDoorwayShowsTheWorkshopCabinetRoomFromThePlayersEye()
    {
        await OpenTheSeam(InFrontOfTheSeam);
        var view = View(_rig.Seam);

        AssertShowsLivePicture(_rig.Seam);
        // The picture's camera stands in the cabinet room, where the player's eye will be once across.
        var inWorkshop = _workshop.ToLocal(view.Camera!.GlobalPosition);
        AssertBool(Mathf.Abs(inWorkshop.X) < 5.8f && Mathf.Abs(inWorkshop.Z) < 5.8f).IsTrue();
        AssertNear(view.Camera.GlobalTransform, PlayerEyeAcross(_rig.Seam));
    }

    [TestCase]
    public async Task TheBackofficeDoorwayPictureShiftsAsThePlayerMoves()
    {
        await OpenTheSeam(InFrontOfTheSeam);
        var before = View(_rig.Seam).Camera!.GlobalPosition;

        await _rig.MovePlayer(_rig.Player.GlobalPosition + HalfAMetreEast);
        await BoundedWait.ProcessFrames(2);

        AssertBool(View(_rig.Seam).Rendering).IsTrue();
        AssertNear(View(_rig.Seam).Camera.GlobalPosition - before, HalfAMetreEast);
    }

    [TestCase]
    public async Task TheWayBackShowsTheBackofficeSpotThePlayerLandsOn()
    {
        await FaceTheReturn(InFrontOfTheReturn);
        var view = View(_return);

        AssertShowsLivePicture(_return);
        var zone = _rig.Shop.GetNode<Area3D>("World/BackofficeZone");
        var inZone = zone.ToLocal(view.Camera!.GlobalPosition);
        AssertBool(Mathf.Abs(inZone.X) < 4f && Mathf.Abs(inZone.Y) < 2f && Mathf.Abs(inZone.Z) < 4f).IsTrue();
        AssertNear(view.Camera.GlobalTransform, PlayerEyeAcross(_return));

        var before = view.Camera.GlobalPosition;
        await _rig.MovePlayer(_rig.Player.GlobalPosition + HalfAMetreEast);
        await BoundedWait.ProcessFrames(2);

        // Facing the other way, the shop side's picture moves the same half metre the player stepped.
        AssertNear(view.Camera.GlobalPosition - before, HalfAMetreEast);
    }

    [TestCase]
    public async Task SteppingThroughShowsThePictureTheDoorwayShowedJustBefore()
    {
        var justOutside = new Vector3(12f, 0.95f, _rig.Seam.GlobalPosition.Z + _rig.Seam.CrossDepth + 0.05f);
        await OpenTheSeam(justOutside);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
        var picture = View(_rig.Seam).Camera!.GlobalTransform;
        var step = new Vector3(0f, 0f, -0.1f);

        await _rig.MovePlayer(_rig.Player.GlobalPosition + step);

        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        AssertNear(_eye.GlobalTransform, new Transform3D(picture.Basis, picture.Origin + step));
    }

    [TestCase]
    public async Task AtTheMomentOfCrossingTheOpeningFillsThePlayersWholeView()
    {
        await OpenTheSeam(InFrontOfTheSeam);
        var eyeHeight = _rig.Seam.ToLocal(_eye.GlobalPosition).Y;
        var opening = _rig.Seam.Opening;
        var depth = _rig.Seam.CrossDepth;

        // The four screen corners of the player's view, looking straight into the doorway from the furthest spot
        // that still crosses, meet the wall's plane inside the opening, so no wall is on screen when the picture
        // turns into the room.
        var up = Mathf.Tan(Mathf.DegToRad(_eye.Fov / 2f));
        var side = up * ScreenAspect;
        foreach (var (x, y) in new[] { (-side, -up), (side, -up), (side, up), (-side, up) })
        {
            AssertBool(Mathf.Abs(x * depth) < opening.HalfWidth).IsTrue();
            AssertBool(eyeHeight + y * depth > opening.Bottom && eyeHeight + y * depth < opening.Top).IsTrue();
        }
    }

    [TestCase]
    public async Task TheOpenBackofficeDoorwayIsABareOpeningOnTheFloorWithAThinGlowingEdge()
    {
        await OpenTheSeam(InFrontOfTheSeam);

        await AssertBareOpening(_rig.Seam);
    }

    [TestCase]
    public async Task TheOpenWayBackIsABareOpeningOnTheFloorWithAThinGlowingEdge()
    {
        await FaceTheReturn(InFrontOfTheReturn);

        await AssertBareOpening(_return);
    }

    private async Task OpenTheSeam(Vector3 spot)
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        _rig.Player.RotationDegrees = Vector3.Zero;
        await _rig.MovePlayer(spot);
        await BoundedWait.ProcessFrames(2);
    }

    private async Task FaceTheReturn(Vector3 workshopSpot)
    {
        _rig.Player.RotationDegrees = new Vector3(0f, 180f, 0f);
        await _rig.MovePlayer(_workshop.ToGlobal(workshopSpot));
        await BoundedWait.ProcessFrames(2);
    }

    // Where the player's eye will be, and which way it will look, once moved through the doorway.
    private Transform3D PlayerEyeAcross(WallSeam doorway)
    {
        var entry = doorway.GlobalTransform;
        var exit = doorway.Exit!.GlobalTransform;
        var eye = _eye.GlobalTransform;
        var turn = exit.Basis * entry.Basis.Inverse();
        return new Transform3D(turn * eye.Basis, exit.Origin + turn * (eye.Origin - entry.Origin));
    }

    private static DoorwayView View(WallSeam doorway) => doorway.GetNode<DoorwayView>(WallSeam.ViewNode);

    private static void AssertShowsLivePicture(WallSeam doorway)
    {
        var view = View(doorway);
        AssertBool(view.Rendering).IsTrue();
        AssertThat(view.Picture!.RenderTargetUpdateMode).IsEqual(SubViewport.UpdateMode.Always);
        AssertBool(view.Surface!.IsVisibleInTree()).IsTrue();
        var shown = ((ShaderMaterial)view.Surface.MaterialOverride)
            .GetShaderParameter(DoorwayView.TextureParameter).As<Texture2D>();
        AssertThat(shown.GetRid()).IsEqual(view.Picture.GetTexture().GetRid());
    }

    private async Task AssertBareOpening(WallSeam doorway)
    {
        using (FastClock.Start())
        {
            await BoundedWait.Expect(() => Mathf.IsEqualApprox(doorway.Door!.Scale.X, 1f), "the doorway to open");
        }

        var meshes = doorway.FindChildren("*", owned: false).OfType<MeshInstance3D>()
            .Where(mesh => mesh.IsVisibleInTree()).ToArray();
        AssertOnlyAThinGlowingEdge(doorway, meshes);
        AssertOnTheFloor(doorway, meshes);
        AssertCutIntoTheWall(doorway);
    }

    // No archway and no glowing crack: nothing but the see-through surface and a thin glowing line along its edge.
    private static void AssertOnlyAThinGlowingEdge(WallSeam doorway, MeshInstance3D[] meshes)
    {
        AssertThat(doorway.FindChildren("*", owned: false).OfType<ShopArtSlot>().Count()).IsEqual(0);
        AssertBool(doorway.Glow!.Visible).IsFalse();
        var edges = meshes.Where(mesh => mesh != View(doorway).Surface).ToArray();
        AssertThat(edges.Length).IsGreaterEqual(3);
        foreach (var edge in edges)
        {
            var size = edge.GetAabb().Size;
            AssertBool(Mathf.Min(size.X, size.Y) <= 0.05f).IsTrue();
            AssertBool(GlowMaterial(edge)?.EmissionEnabled == true).IsTrue();
        }
    }

    // The opening's bottom edge lies on the floor, and nothing of the doorway reaches below it.
    private void AssertOnTheFloor(WallSeam doorway, MeshInstance3D[] meshes)
    {
        var floor = FloorBelow(doorway);
        var surface = View(doorway).Surface!;
        AssertBool(Mathf.Abs((surface.GlobalTransform * surface.GetAabb()).Position.Y - floor) < 0.01f).IsTrue();
        foreach (var mesh in meshes)
            AssertBool((mesh.GlobalTransform * mesh.GetAabb()).Position.Y >= floor - 0.005f).IsTrue();
    }

    // The wall beside the opening stands within a few centimetres of its surface.
    private void AssertCutIntoTheWall(WallSeam doorway)
    {
        var surfaceDepth = doorway.ToLocal(View(doorway).Surface!.GlobalPosition).Z;
        var beside = doorway.Opening.HalfWidth + 0.3f;
        var wall = Hit(doorway.ToGlobal(new Vector3(beside, 0f, 1f)), doorway.ToGlobal(new Vector3(beside, 0f, -0.5f)));
        AssertBool(wall.HasValue).IsTrue();
        AssertBool(Mathf.Abs(doorway.ToLocal(wall!.Value).Z - surfaceDepth) < 0.06f).IsTrue();
    }

    private float FloorBelow(WallSeam doorway)
    {
        var front = doorway.ToGlobal(new Vector3(0f, doorway.Opening.Bottom, 0.3f));
        var hit = Hit(front + Vector3.Up, front + Vector3.Down * 2f);
        AssertBool(hit.HasValue).IsTrue();
        return hit!.Value.Y;
    }

    private Vector3? Hit(Vector3 from, Vector3 to)
    {
        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.Exclude = [_rig.Player.GetRid()];
        var hit = _rig.Shop.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : hit["position"].AsVector3();
    }

    private static StandardMaterial3D? GlowMaterial(MeshInstance3D mesh)
    {
        return (mesh.MaterialOverride ?? mesh.Mesh?.SurfaceGetMaterial(0)) as StandardMaterial3D;
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        AssertBool(actual.DistanceTo(expected) < Tolerance).IsTrue();
    }

    private static void AssertNear(Transform3D actual, Transform3D expected)
    {
        AssertNear(actual.Origin, expected.Origin);
        AssertBool((-actual.Basis.Z).DistanceTo(-expected.Basis.Z) < Tolerance).IsTrue();
    }
}
