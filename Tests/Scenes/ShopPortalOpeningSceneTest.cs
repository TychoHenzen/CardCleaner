using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Scripts.Features.Portal.Models;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Each doorway is a real opening in its wall (#685): the player's capsule fits through the gap while the shop's back
/// wall stays solid unless the seam is open, the workshop's way back is a permanent gap with floor behind it, the
/// shop's doorway plane is the wall art's main face, and an open doorway is a bare opening down to the floor with
/// only a thin glowing edge.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPortalOpeningSceneTest
{
    private const float Tolerance = 0.05f;

    private ShopSeamRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await ShopSeamRig.Create();
    }

    [AfterTest]
    public void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public async Task ThePlayerCapsuleFitsThroughTheOpenGapAndTheWallBlocksItOtherwise()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var ahead = new Vector3(0f, 0f, -3f);
        _rig.Player.GlobalPosition = ShopSeamRig.InFrontOfTheSeam;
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
        _rig.Player.GlobalPosition = ShopSeamRig.InFrontOfTheSeam + new Vector3(0f, 0f, 1f);
        AssertBool(_rig.Player.MoveAndCollide(ahead, true) != null).IsTrue();

        // Open: the plug is out of the wall and the capsule goes straight through to the other side of the wall.
        await _rig.MovePlayer(ShopSeamRig.InFrontOfTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);
        AssertBool(_rig.Seam.Plug!.Disabled).IsTrue();
        AssertBool(_rig.Player.MoveAndCollide(ahead, true) == null).IsTrue();
    }

    [TestCase]
    public async Task TheBackWallBesideTheOpenGapStillBlocksThePlayer()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.InFrontOfTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);

        // 1.6 m either side of the doorway's middle there is wall, and the lintel stays over the opening.
        foreach (var x in new[] { 10.4f, 13.6f })
        {
            _rig.Player.GlobalPosition = new Vector3(x, 0.95f, -6.4f);
            AssertBool(_rig.Player.MoveAndCollide(new Vector3(0f, 0f, -3f), true) != null).IsTrue();
        }

        AssertBool(_rig.Hit(new Vector3(12f, 3.2f, -6.4f), new Vector3(12f, 3.2f, -8.4f)).HasValue).IsTrue();
    }

    [TestCase]
    public async Task TheWayBacksGapInTheWorkshopWallIsPermanentWithFloorBehindIt()
    {
        await _rig.FaceTheReturn(ShopSeamRig.InFrontOfTheReturn);
        AssertThat(_rig.ReturnSeam.Phase).IsEqual(SeamPhase.Open);
        AssertThat(_rig.ReturnSeam.Plug).IsNull();

        // The wall's 2 m gap lets the capsule through at its middle and edges, with the floor right on the other side.
        foreach (var x in new[] { -3.8f, -4.2f, -3.4f })
        {
            var inGap = _rig.Workshop.ToGlobal(new Vector3(x, 0.95f, 6f));
            AssertBool(Overlaps(inGap)).IsFalse();
            AssertBool(_rig.Hit(inGap + Vector3.Down * 0.3f, inGap + Vector3.Down * 1.5f).HasValue).IsTrue();
            AssertBool(WorkshopWallStandsAt(x, 1f)).IsFalse();
        }

        // Wall stands each side of the gap and a lintel spans it above the opening's top.
        foreach (var x in new[] { -5.2f, -2.4f })
            AssertBool(WorkshopWallStandsAt(x, 1f)).IsTrue();
        AssertBool(WorkshopWallStandsAt(-3.8f, 3.3f)).IsTrue();
    }

    // Whether a ray through the way back's wall, at this workshop-local x and height, meets anything.
    private bool WorkshopWallStandsAt(float x, float y)
    {
        var from = _rig.Workshop.ToGlobal(new Vector3(x, y, 5.4f));
        return _rig.Hit(from, _rig.Workshop.ToGlobal(new Vector3(x, y, 6.6f))).HasValue;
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
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);

        await AssertBareOpening(_rig.Seam);
    }

    [TestCase]
    public async Task TheOpenWayBackIsABareOpeningOnTheFloorWithAThinGlowingEdge()
    {
        await _rig.FaceTheReturn(ShopSeamRig.InFrontOfTheReturn);

        await AssertBareOpening(_rig.ReturnSeam);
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

    private async Task AssertBareOpening(WallSeam doorway)
    {
        await ShopSeamRig.WaitForTheDoorToOpen(doorway);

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
        var view = ShopSeamRig.View(doorway);
        var edges = meshes.Where(mesh => mesh != view.Surface && mesh != view.Recess).ToArray();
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
        var surface = ShopSeamRig.View(doorway).Surface!;
        AssertBool(Mathf.Abs((surface.GlobalTransform * surface.GetAabb()).Position.Y - floor) < 0.01f).IsTrue();
        foreach (var mesh in meshes)
            AssertBool((mesh.GlobalTransform * mesh.GetAabb()).Position.Y >= floor - 0.005f).IsTrue();
    }

    // The wall beside the opening stands within about a hand's breadth of its surface: the shop's wall collision is a
    // 0.3 m box centred on the wall art, so it stands 0.15 m proud of it, and the workshop's cells stand on it exactly.
    private void AssertCutIntoTheWall(WallSeam doorway)
    {
        var surfaceDepth = doorway.ToLocal(ShopSeamRig.View(doorway).Surface!.GlobalPosition).Z;
        var beside = doorway.Opening.HalfWidth + 0.3f;
        var from = doorway.ToGlobal(new Vector3(beside, 0f, 1f));
        var wall = _rig.Hit(from, doorway.ToGlobal(new Vector3(beside, 0f, -0.5f)));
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
        var hit = _rig.Hit(front + Vector3.Up, front + Vector3.Down * 2f);
        AssertBool(hit.HasValue).IsTrue();
        return hit!.Value.Y;
    }

    private static StandardMaterial3D? GlowMaterial(MeshInstance3D mesh)
    {
        return (mesh.MaterialOverride ?? mesh.Mesh?.SurfaceGetMaterial(0)) as StandardMaterial3D;
    }
}
