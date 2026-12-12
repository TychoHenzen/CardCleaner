using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Scripts.Features.Portal.Models;
using CardCleaner.Scripts.Features.Shop.Building;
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

    // A spot in the backoffice 1.5 m in front of the seam, and the same spot half a metre to the east.
    private static readonly Vector3 InFrontOfTheSeam = new(12f, 0.95f, -6.4f);
    private static readonly Vector3 HalfAMetreEast = new(0.5f, 0f, 0f);

    // A workshop-local spot 1.5 m in front of the way back.
    private static readonly Vector3 InFrontOfTheReturn = new(-3.8f, 0.95f, 4.3f);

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
    public async Task TheEyeCrossesAtTheDoorwaysPlaneAndNotBefore()
    {
        await OpenTheSeam(InFrontOfTheSeam);
        var plane = _rig.Seam.GlobalPosition.Z;

        await _rig.MovePlayer(new Vector3(12f, 0.95f, plane + 0.02f));
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);

        await _rig.MovePlayer(new Vector3(12f, 0.95f, plane - 0.02f));
        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
    }

    [TestCase]
    public async Task AnEyeAboveTheOpeningDoesNotCrossEvenWithTheBodyInsideIt()
    {
        await OpenTheSeam(InFrontOfTheSeam);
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
        await OpenTheSeam(justOutside);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
        var picture = View(_rig.Seam).Camera!.GlobalTransform;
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
        await OpenTheSeam(InFrontOfTheSeam);

        // 1.5 m from the wall the opening does not fill the view, so wall shows beside it.
        AssertBool(Pixels(_rig.Seam).Wall > 0).IsTrue();
    }

    [TestCase]
    public async Task WhereTheNearPlanePassesThroughTheSurfaceTheShallowBoxStillShowsThePicture()
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = NormalScreen;
        await OpenTheSeam(InFrontOfTheSeam);
        await WaitForTheDoorToOpen(_rig.Seam);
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
        await OpenTheSeam(InFrontOfTheSeam);
        var view = View(_rig.Seam);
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

    [TestCase]
    public async Task ThePlayerCapsuleFitsThroughTheOpenGapAndTheWallBlocksItOtherwise()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var ahead = new Vector3(0f, 0f, -3f);
        _rig.Player.GlobalPosition = InFrontOfTheSeam;
        await ShopSeamRig.Settle();

        // No special card: the seam is hidden, and the back wall stops the capsule at the seam's own column.
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Hidden);
        AssertBool(_rig.Seam.Plug!.Disabled).IsFalse();
        AssertBool(_rig.Player.MoveAndCollide(ahead, true) != null).IsTrue();

        // Holding a special card but still far from the wall: glowing, so still solid.
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Glowing);
        AssertBool(_rig.Seam.Plug!.Disabled).IsFalse();
        _rig.Player.GlobalPosition = InFrontOfTheSeam + new Vector3(0f, 0f, 1f);
        AssertBool(_rig.Player.MoveAndCollide(ahead, true) != null).IsTrue();

        // Open: the plug is out of the wall and the capsule goes straight through to the other side of the wall.
        await _rig.MovePlayer(InFrontOfTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);
        AssertBool(_rig.Seam.Plug!.Disabled).IsTrue();
        AssertBool(_rig.Player.MoveAndCollide(ahead, true) == null).IsTrue();
    }

    [TestCase]
    public async Task TheBackWallBesideTheOpenGapStillBlocksThePlayer()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(InFrontOfTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);

        // 1.6 m either side of the doorway's middle there is wall, and the lintel stays over the opening.
        foreach (var x in new[] { 10.4f, 13.6f })
        {
            _rig.Player.GlobalPosition = new Vector3(x, 0.95f, -6.4f);
            AssertBool(_rig.Player.MoveAndCollide(new Vector3(0f, 0f, -3f), true) != null).IsTrue();
        }

        AssertBool(Hit(new Vector3(12f, 3.2f, -6.4f), new Vector3(12f, 3.2f, -8.4f)).HasValue).IsTrue();
    }

    [TestCase]
    public async Task TheWayBacksGapInTheWorkshopWallIsPermanentWithFloorBehindIt()
    {
        await FaceTheReturn(InFrontOfTheReturn);
        AssertThat(_return.Phase).IsEqual(SeamPhase.Open);
        AssertThat(_return.Plug).IsNull();

        // The wall's 2 m gap lets the capsule through at its middle and edges, with the floor right on the other side.
        foreach (var x in new[] { -3.8f, -4.2f, -3.4f })
        {
            var inGap = _workshop.ToGlobal(new Vector3(x, 0.95f, 6f));
            AssertBool(Overlaps(inGap)).IsFalse();
            AssertBool(Hit(inGap + Vector3.Down * 0.3f, inGap + Vector3.Down * 1.5f).HasValue).IsTrue();
            AssertBool(Hit(_workshop.ToGlobal(new Vector3(x, 1f, 5.4f)), _workshop.ToGlobal(new Vector3(x, 1f, 6.6f)))
                .HasValue).IsFalse();
        }

        // Wall stands each side of the gap and a lintel spans it above the opening's top.
        foreach (var x in new[] { -5.2f, -2.4f })
            AssertBool(Hit(_workshop.ToGlobal(new Vector3(x, 1f, 5.4f)), _workshop.ToGlobal(new Vector3(x, 1f, 6.6f)))
                .HasValue).IsTrue();
        AssertBool(Hit(_workshop.ToGlobal(new Vector3(-3.8f, 3.3f, 5.4f)),
            _workshop.ToGlobal(new Vector3(-3.8f, 3.3f, 6.6f))).HasValue).IsTrue();
    }

    [TestCase]
    public void TheBackWallsMainFaceIsAtTheBackofficeDoorwaysPlane()
    {
        var wall = _rig.Shop.GetNode("World/Walls/BackWall");
        AssertWallFaceIsAtThePlane(_rig.Seam, wall.GetNode<Node3D>("Panel_2"), wall.GetNode<Node3D>("Panel_3"));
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

    // Walks the player in, one physics step at a time at walking speed, along the way they face and from 1.5 m in
    // front of the doorway until it moves them. The frame just before that must show the wall nowhere beside the
    // opening, and nothing of the room behind the surface where the near plane has cut it away.
    private async Task AssertWalkInShowsNoWall(Vector3 crossingPoint, float yawDegrees, Vector2I screen)
    {
        ((SceneTree)Engine.GetMainLoop()).Root.Size = screen;
        await OpenTheSeam(InFrontOfTheSeam);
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

    // What each of a grid of screen points shows, as the camera cuts it: the picture, the wall beside the opening,
    // the inside of the wall where the near plane has passed through the surface, or the room.
    private (int Wall, int Leak) Pixels(WallSeam doorway)
    {
        var size = _eye.GetViewport().GetVisibleRect().Size;
        var counts = new int[4];
        for (var row = 0; row < Rows; row++)
        for (var column = 0; column < Columns; column++)
        {
            var screen = new Vector2(size.X * column / (Columns - 1), size.Y * row / (Rows - 1));
            counts[(int)Look(doorway, _eye.ProjectPosition(screen, _eye.Near), _eye.ProjectRayNormal(screen))]++;
        }

        return (counts[(int)Seen.Wall], counts[(int)Seen.Leak]);
    }

    // The ray starts on the near plane: anything nearer is cut away, so a start behind the doorway's plane is inside
    // the wall unless the shallow box is there.
    private static Seen Look(WallSeam doorway, Vector3 worldStart, Vector3 worldDirection)
    {
        var toLocal = doorway.GlobalTransform.AffineInverse();
        var start = toLocal * worldStart;
        var direction = toLocal.Basis * worldDirection;
        var recess = View(doorway).Recess!;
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

    private bool Overlaps(Vector3 spot)
    {
        var shape = _rig.Player.GetNode<CollisionShape3D>("CollisionShape3D").Shape;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, spot),
            CollisionMask = _rig.Player.CollisionMask,
            Exclude = [_rig.Player.GetRid()]
        };
        return _rig.Shop.GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0;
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

    private static async Task WaitForTheDoorToOpen(WallSeam doorway)
    {
        using (FastClock.Start())
        {
            await BoundedWait.Expect(() => Mathf.IsEqualApprox(doorway.Door!.Scale.X, 1f), "the doorway to open");
        }
    }

    private async Task AssertBareOpening(WallSeam doorway)
    {
        await WaitForTheDoorToOpen(doorway);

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
        var edges = meshes.Where(mesh => mesh != View(doorway).Surface && mesh != View(doorway).Recess).ToArray();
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

    // The wall beside the opening stands within about a hand's breadth of its surface: the shop's wall collision is a
    // 0.3 m box centred on the wall art, so it stands 0.15 m proud of it, and the workshop's cells stand on it exactly.
    private void AssertCutIntoTheWall(WallSeam doorway)
    {
        var surfaceDepth = doorway.ToLocal(View(doorway).Surface!.GlobalPosition).Z;
        var beside = doorway.Opening.HalfWidth + 0.3f;
        var wall = Hit(doorway.ToGlobal(new Vector3(beside, 0f, 1f)), doorway.ToGlobal(new Vector3(beside, 0f, -0.5f)));
        AssertBool(wall.HasValue).IsTrue();
        AssertBool(Mathf.Abs(doorway.ToLocal(wall!.Value).Z - surfaceDepth) < 0.16f).IsTrue();
    }

    // What the player sees of the wall around the opening is its art, so the doorway's plane, where the eye crosses
    // and the surface stands, must be the art's main face. The art has lips that stand a few centimetres proud of it
    // along the bottom and the top, so the face is the plane that most of the visible area faces the shop from. Any
    // other plane leaves art in front of the picture in the last centimetres of the approach, where the camera's
    // near plane has cut the surface away, or leaves a gap between the wall and the doorway.
    private static void AssertWallFaceIsAtThePlane(WallSeam doorway, params Node3D[] panels)
    {
        var plane = doorway.GlobalPosition.Z;
        foreach (var panel in panels)
        {
            var meshes = panel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
                .Where(mesh => mesh.IsVisibleInTree() && mesh.Mesh != null).ToArray();
            AssertBool(meshes.Length > 0).IsTrue();
            foreach (var mesh in meshes)
                AssertBool(Mathf.Abs(MainFaceDepth(mesh) - plane) < 0.002f).IsTrue();
        }
    }

    // The depth, to the millimetre, that the largest area of front faces looking along +Z lies at.
    private static float MainFaceDepth(MeshInstance3D mesh)
    {
        var vertices = mesh.Mesh.GetFaces();
        var areaByDepth = new Dictionary<int, float>();
        for (var i = 0; i + 2 < vertices.Length; i += 3)
        {
            var a = mesh.GlobalTransform * vertices[i];
            var b = mesh.GlobalTransform * vertices[i + 1];
            var c = mesh.GlobalTransform * vertices[i + 2];
            var cross = (b - a).Cross(c - a);
            // Godot winds front faces clockwise, so a face looking along +Z has a cross product pointing along -Z.
            if (-cross.Z < 0.99f * cross.Length())
                continue;
            var key = Mathf.RoundToInt(a.Z * 1000f);
            areaByDepth[key] = areaByDepth.GetValueOrDefault(key) + cross.Length() / 2f;
        }

        AssertBool(areaByDepth.Count > 0).IsTrue();
        return areaByDepth.MaxBy(pair => pair.Value).Key / 1000f;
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
