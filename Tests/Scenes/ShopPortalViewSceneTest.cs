using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The open doorways show the other area live (#685): the backoffice seam shows the workshop's cabinet room, the
/// way back shows the backoffice spot the player lands on, the picture is taken from where the player's eye will be
/// after crossing, so stepping through shows no jump, and an open doorway is a bare opening down to the floor with
/// only a thin glowing edge. The player crosses when their eye reaches the doorway's plane, where the wall around the
/// opening is edge-on, so no wall is on screen in the frame before, whether they walk in off-centre, turned or on a
/// very wide screen.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPortalViewSceneTest
{
    private const float Tolerance = 0.05f;

    // The game's window is Godot's default 1152 x 648, a 16:9 screen, and a fullscreen window on a super-ultrawide
    // monitor is 32:9.
    private static readonly Vector2I NormalScreen = new(1152, 648);
    private static readonly Vector2I WideScreen = new(3200, 900);

    // The screen is sampled on a grid of rays, edges included.
    private const int Columns = 41;
    private const int Rows = 23;

    // How far the eye is from the doorway's plane when a walk starts.
    private const float WalkStart = 1.5f;
    private const int MostWalkSteps = 40;

    // Half a metre to the east.
    private static readonly Vector3 HalfAMetreEast = new(0.5f, 0f, 0f);

    private ShopSeamRig _rig = null!;
    private WallSeam _return = null!;
    private Node3D _workshop = null!;
    private Camera3D _eye = null!;
    private Vector2I _savedScreen;

    [BeforeTest]
    public async Task Setup()
    {
        // A headless window is 64 x 64, so each test that looks at the screen sets the shape it needs.
        _savedScreen = ((SceneTree)Engine.GetMainLoop()).Root.Size;
        _rig = await ShopSeamRig.Create();
        _workshop = _rig.Shop.GetNode<Node3D>("World/Workshop");
        _return = _workshop.GetNode<WallSeam>("ReturnSeam");
        _eye = _rig.Player.GetNode<Camera3D>("Head/Camera3D");
    }

    [AfterTest]
    public void Teardown()
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = _savedScreen;
        TestServices.Reset();
    }

    [TestCase]
    public async Task AGlowingSeamShowsNothingThroughIt()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await BoundedWait.ProcessFrames(2);

        AssertBool(ShopSeamRig.View(_rig.Seam).Rendering).IsFalse();
        AssertBool(_rig.Seam.Door!.Visible).IsFalse();
    }

    [TestCase]
    public async Task TheOpenBackofficeDoorwayShowsTheWorkshopCabinetRoomFromThePlayersEye()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var view = ShopSeamRig.View(_rig.Seam);

        AssertShowsLivePicture(_rig.Seam);
        // The picture's camera stands in the cabinet room, where the player's eye will be once across.
        var inWorkshop = _workshop.ToLocal(view.Camera!.GlobalPosition);
        AssertBool(Mathf.Abs(inWorkshop.X) < 5.8f && Mathf.Abs(inWorkshop.Z) < 5.8f).IsTrue();
        AssertNear(view.Camera.GlobalTransform, PlayerEyeAcross(_rig.Seam));
    }

    [TestCase]
    public async Task TheBackofficeDoorwayPictureShiftsAsThePlayerMoves()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var before = ShopSeamRig.View(_rig.Seam).Camera!.GlobalPosition;

        await _rig.MovePlayer(_rig.Player.GlobalPosition + HalfAMetreEast);
        await BoundedWait.ProcessFrames(2);

        AssertBool(ShopSeamRig.View(_rig.Seam).Rendering).IsTrue();
        AssertNear(ShopSeamRig.View(_rig.Seam).Camera.GlobalPosition - before, HalfAMetreEast);
    }

    [TestCase]
    public async Task TheWayBackShowsTheBackofficeSpotThePlayerLandsOn()
    {
        await _rig.FaceTheReturn(ShopSeamRig.InFrontOfTheReturn);
        var view = ShopSeamRig.View(_return);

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
    public async Task TheEyeCrossesAtTheDoorwaysPlaneAndNotBefore()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var plane = _rig.Seam.GlobalPosition.Z;

        await _rig.MovePlayer(new Vector3(12f, 0.95f, plane + 0.02f));
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);

        await _rig.MovePlayer(new Vector3(12f, 0.95f, plane - 0.02f));
        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
    }

    [TestCase]
    public async Task AnEyeAboveTheOpeningDoesNotCrossEvenWithTheBodyInsideIt()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        _rig.Player.CollisionMask = 0;
        var plane = _rig.Seam.GlobalPosition.Z;

        // The body's centre is 2.1 m above the floor, inside the 2.7 m opening, but the camera 0.9 m above it is not.
        await _rig.MovePlayer(new Vector3(12f, 2.1f, plane - 0.02f));

        AssertThat(_eye.GlobalPosition.Y).IsGreater(_rig.Seam.GlobalPosition.Y + _rig.Seam.DoorTop);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
    }

    [TestCase]
    public async Task SteppingThroughShowsThePictureTheDoorwayShowedJustBefore()
    {
        var justOutside = new Vector3(12f, 0.95f, _rig.Seam.GlobalPosition.Z + 0.05f);
        await _rig.OpenTheSeam(justOutside);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
        var picture = ShopSeamRig.View(_rig.Seam).Camera!.GlobalTransform;
        var step = new Vector3(0f, 0f, -0.1f);

        await _rig.MovePlayer(_rig.Player.GlobalPosition + step);

        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        AssertNear(_eye.GlobalTransform, new Transform3D(picture.Basis, picture.Origin + step));
    }

    [TestCase]
    public async Task WalkingInOffCentreShowsNoWallBesideTheOpeningJustBeforeCrossing()
    {
        // 0.8 m east of the doorway's middle, looking straight at it. The capsule cannot stand there against the
        // wall, so the eye is placed where it would be; the capsule test below pins what it reaches.
        await AssertWalkInShowsNoWall(new Vector3(12.8f, 0.95f, _rig.Seam.GlobalPosition.Z), 0f, NormalScreen);
    }

    [TestCase]
    public async Task WalkingInTurnedThirtyDegreesShowsNoWallBesideTheOpeningJustBeforeCrossing()
    {
        // Turned 30 degrees to the left and walking along that line, so the eye reaches the plane at the doorway's
        // middle and the wall on the side the player turned towards is the one that could show.
        await AssertWalkInShowsNoWall(new Vector3(12f, 0.95f, _rig.Seam.GlobalPosition.Z), 30f, NormalScreen);
    }

    [TestCase]
    public async Task WalkingInOnAThirtyTwoByNineScreenShowsNoWallBesideTheOpeningJustBeforeCrossing()
    {
        // Half a metre off-centre, as far as the capsule reaches, on a screen far wider than the game's window.
        await AssertWalkInShowsNoWall(new Vector3(12.5f, 0.95f, _rig.Seam.GlobalPosition.Z), 0f, WideScreen);
    }

    [TestCase]
    public async Task FromFarAwayTheCheckSeesWallBesideTheOpening()
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = NormalScreen;
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);

        // 1.5 m from the wall the opening does not fill the view, so wall shows beside it.
        AssertBool(Pixels(_rig.Seam).Wall > 0).IsTrue();
    }

    [TestCase]
    public async Task WhereTheNearPlanePassesThroughTheSurfaceTheShallowBoxStillShowsThePicture()
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = NormalScreen;
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        await ShopSeamRig.WaitForTheDoorToOpen(_rig.Seam);
        _rig.Player.CollisionMask = 0;
        var plane = _rig.Seam.GlobalPosition.Z;

        // The eye is closer to the wall than the camera's near plane, so the surface is cut away, at the plane
        // itself and half a metre off-centre.
        foreach (var (x, depth) in new[] { (12f, 0.03f), (12f, 0.005f), (12.5f, 0.02f), (11.5f, 0.001f) })
        {
            await _rig.MovePlayer(new Vector3(x, 0.95f, plane + depth));
            AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
            var pixels = Pixels(_rig.Seam);
            AssertThat(pixels.Leak).IsEqual(0);
            AssertThat(pixels.Wall).IsEqual(0);
        }
    }

    [TestCase]
    public async Task TheShallowBoxShowsThePictureOnTheSurfaceLayerInsideTheWall()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var view = ShopSeamRig.View(_rig.Seam);
        var recess = view.Recess!;

        AssertBool(recess.IsVisibleInTree()).IsTrue();
        AssertThat(recess.Layers).IsEqual(DoorwayView.SurfaceLayer);
        AssertBool(recess.GetAabb().Size.Z > 0.1f).IsTrue();
        var shown = ((ShaderMaterial)recess.MaterialOverride).GetShaderParameter(DoorwayView.TextureParameter)
            .As<Texture2D>();
        AssertThat(shown.GetRid()).IsEqual(view.Picture!.GetTexture().GetRid());
        // Behind the doorway's plane, so it never stands in front of the room.
        var box = _rig.Seam.GlobalTransform.AffineInverse() * (recess.GlobalTransform * recess.GetAabb());
        AssertBool(box.End.Z <= 0.001f).IsTrue();
    }

    // Walks the player in, one physics step at a time at walking speed, along the way they face and from 1.5 m in
    // front of the doorway until it moves them. The frame just before that must show the wall nowhere beside the
    // opening, and nothing of the room behind the surface where the near plane has cut it away.
    private async Task AssertWalkInShowsNoWall(Vector3 crossingPoint, float yawDegrees, Vector2I screen)
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = screen;
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        // The eye is placed with no body in the way: where the capsule can stand is pinned by its own test.
        _rig.Player.CollisionMask = 0;
        _rig.Player.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
        var forward = _rig.Player.GlobalTransform.Basis * Vector3.Forward;
        var step = forward * (_rig.Shop.GetNode<GameSettings>("Services/GameSettings").MovementSpeed
                              / Engine.PhysicsTicksPerSecond);
        var spot = crossingPoint - forward * (WalkStart / Mathf.Abs(forward.Z));

        await _rig.MovePlayer(spot);
        AssertBool(Pixels(_rig.Seam).Wall > 0).IsTrue();
        var before = Pixels(_rig.Seam);
        for (var i = 0; i < MostWalkSteps && _rig.Seam.CrossingCount == 0; i++)
        {
            before = Pixels(_rig.Seam);
            spot += step;
            await _rig.MovePlayer(spot);
        }

        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        AssertThat(before.Wall).IsEqual(0);
        AssertThat(before.Leak).IsEqual(0);
    }

    private enum Seen { Picture, Wall, Leak, Room }

    private readonly record struct Counted(int Wall, int Leak);

    // What each of a grid of screen points shows, as the camera cuts it: the picture, the wall beside the opening,
    // the inside of the wall where the near plane has passed through the surface, or the room.
    private Counted Pixels(WallSeam doorway)
    {
        var size = _eye.GetViewport().GetVisibleRect().Size;
        var counts = new int[4];
        for (var row = 0; row < Rows; row++)
        for (var column = 0; column < Columns; column++)
        {
            var screen = new Vector2(size.X * column / (Columns - 1), size.Y * row / (Rows - 1));
            counts[(int)Look(doorway, _eye.ProjectPosition(screen, _eye.Near), _eye.ProjectRayNormal(screen))]++;
        }

        return new Counted(counts[(int)Seen.Wall], counts[(int)Seen.Leak]);
    }

    // The ray starts on the near plane: anything nearer is cut away, so a start behind the doorway's plane is inside
    // the wall unless the shallow box is there.
    private static Seen Look(WallSeam doorway, Vector3 worldStart, Vector3 worldDirection)
    {
        var toLocal = doorway.GlobalTransform.AffineInverse();
        var start = toLocal * worldStart;
        var direction = toLocal.Basis * worldDirection;
        var recess = ShopSeamRig.View(doorway).Recess!;
        if (start.Z <= 0f)
            return recess.GetAabb().HasPoint(recess.ToLocal(worldStart)) ? Seen.Picture : Seen.Leak;
        if (direction.Z >= 0f)
            return Seen.Room;

        var onPlane = start + direction * (start.Z / -direction.Z);
        var opening = doorway.Opening;
        if (Mathf.Abs(onPlane.X) <= opening.HalfWidth && onPlane.Y >= opening.Bottom && onPlane.Y <= opening.Top)
            return Seen.Picture;
        return onPlane.Y < opening.Bottom ? Seen.Room : Seen.Wall;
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

    private static void AssertShowsLivePicture(WallSeam doorway)
    {
        var view = ShopSeamRig.View(doorway);
        AssertBool(view.Rendering).IsTrue();
        AssertThat(view.Picture!.RenderTargetUpdateMode).IsEqual(SubViewport.UpdateMode.Always);
        AssertBool(view.Surface!.IsVisibleInTree()).IsTrue();
        var shown = ((ShaderMaterial)view.Surface.MaterialOverride)
            .GetShaderParameter(DoorwayView.TextureParameter).As<Texture2D>();
        AssertThat(shown.GetRid()).IsEqual(view.Picture.GetTexture().GetRid());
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
