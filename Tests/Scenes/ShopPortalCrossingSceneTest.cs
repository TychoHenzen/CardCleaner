using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The player crosses a doorway when their eye reaches its plane (#685), and the frame just before shows no wall: the
/// wall around the opening is edge-on in that plane, so none is on screen whether they walk in off-centre, turned or
/// on a very wide screen, and where the camera's near plane has cut the surface away the shallow box behind it still
/// shows the picture. Stepping through shows the picture the doorway showed just before.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPortalCrossingSceneTest
{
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

    private ShopSeamRig _rig = null!;
    private Camera3D _eye = null!;
    private Vector2I _savedScreen;

    [BeforeTest]
    public async Task Setup()
    {
        // A headless window is 64 x 64, so each test that looks at the screen sets the shape it needs.
        _savedScreen = ((SceneTree)Engine.GetMainLoop()).Root.Size;
        _rig = await ShopSeamRig.Create();
        _eye = _rig.Eye;
    }

    [AfterTest]
    public void Teardown()
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = _savedScreen;
        TestServices.Reset();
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
        ShopSeamRig.AssertNear(_eye.GlobalTransform, new Transform3D(picture.Basis, picture.Origin + step));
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

    private enum Seen { Picture, Wall, Leak, Room }

    private readonly record struct Counted(int Wall, int Leak);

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
}
