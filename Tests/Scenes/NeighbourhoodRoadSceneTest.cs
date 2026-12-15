using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The road in front of the shop is one unbroken band of dark asphalt that the project builds itself, from the
/// kerb to the far sidewalk and along the whole street to the boundary. It is 21 plain boxes (Road_00 to Road_20)
/// that touch end to end and share one asphalt material, so no seam shows between them. It is not made of the
/// city pack's block tiles (a pale slab, grass and a cross street each), whose edges would show on it every few
/// metres, and the boxes need no pack file, so they fill the strip whether or not the art is imported.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NeighbourhoodRoadSceneTest
{
    private const int BoxCount = 21;
    private const float Seam = 0.01f;
    // ASSUMPTION: the strip is the volume the 21 pack tiles covered, x -60 to 97.5 from the west to the east end.
    private const float StripWest = -60f;
    private const float StripEast = 97.5f;
    private const float KerbHeight = 0.15f;
    private const float DarkestForAGreyReadAsLight = 0.3f;
    private const float MostColourForAGrey = 0.05f;

    private Node3D _neighbourhood = null!;
    private List<MeshInstance3D> _boxes = null!;
    private Aabb _asphalt;

    [BeforeTest]
    public async Task Setup()
    {
        var shop = ShopSceneServices.Instantiate();
        AddNode(shop);
        await ShopPauseRig.SettleAsync();
        _neighbourhood = SceneNodes.Require(shop, "Neighbourhood");
        _boxes = Boxes();
        _asphalt = _boxes.Skip(1).Aggregate(WorldBox(_boxes[0]), (union, box) => union.Merge(WorldBox(box)));
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    // E1 and E2: the road is nothing but 21 visible asphalt boxes, so no tile edge, grass or pale slab can show on
    // it, and each box meets the next with no gap, overlap or step in height or width.
    [TestCase]
    public void TheRoadIsTwentyOneAsphaltBoxesThatMeetWithoutAGapOrAStep()
    {
        var road = SceneNodes.Require(_neighbourhood, "Road");

        AssertThat(road.GetChildCount())
            .OverrideFailureMessage($"{road.GetPath()} holds {road.GetChildCount()} children, not {BoxCount} boxes")
            .IsEqual(BoxCount);
        AssertThat(SceneNodes.Descendants(road).Count())
            .OverrideFailureMessage($"{road.GetPath()} holds more than the {BoxCount} boxes")
            .IsEqual(BoxCount);
        for (var index = 0; index < BoxCount; index++)
        {
            var box = _boxes[index];
            AssertThat(box.Name.ToString()).IsEqual($"Road_{index:00}");
            AssertThat(box.Mesh is BoxMesh && box.IsVisibleInTree())
                .OverrideFailureMessage($"{box.Name} is not a visible box")
                .IsTrue();
            AssertThat(box.GetChildCount()).OverrideFailureMessage($"{box.Name} has a body or child").IsEqual(0);
        }

        var material = SharedMaterial();
        AssertThat(_boxes.All(box => box.Mesh.SurfaceGetMaterial(0).GetInstanceId() == material.GetInstanceId()))
            .OverrideFailureMessage("a box has an asphalt material of its own")
            .IsTrue();
        for (var index = 1; index < BoxCount; index++)
        {
            AssertBoxesMeet(WorldBox(_boxes[index - 1]), WorldBox(_boxes[index]), index);
        }
    }

    // E1: a person looking across the street calls this colour dark grey asphalt. The 21 boxes share one material,
    // so one check on it is a check on every box.
    [TestCase]
    public void TheAsphaltIsDarkGreyAndOpaque()
    {
        var material = SharedMaterial() as StandardMaterial3D;
        AssertThat(material).OverrideFailureMessage("the asphalt has no standard material").IsNotNull();

        var colour = material!.AlbedoColor;
        var brightest = Mathf.Max(colour.R, Mathf.Max(colour.G, colour.B));
        var dimmest = Mathf.Min(colour.R, Mathf.Min(colour.G, colour.B));
        AssertThat(brightest <= DarkestForAGreyReadAsLight)
            .OverrideFailureMessage($"the asphalt {colour} is not dark")
            .IsTrue();
        AssertThat(brightest - dimmest <= MostColourForAGrey)
            .OverrideFailureMessage($"the asphalt {colour} is not grey")
            .IsTrue();
        AssertThat(colour.A >= 1f && material.Transparency == BaseMaterial3D.TransparencyEnum.Disabled)
            .OverrideFailureMessage("the asphalt lets the grass below show through")
            .IsTrue();
        AssertThat(material.AlbedoTexture).OverrideFailureMessage("a texture would print a pattern on it").IsNull();
    }

    // E1: the band meets the kerb at one side and the far sidewalk at the other, so no grass shows between them.
    [TestCase]
    public void TheAsphaltRunsFromTheKerbToTheFarSidewalk()
    {
        var kerb = WorldBox(Mesh("Kerb"));
        var farSidewalk = NeighbourhoodSolids.BoxOf(_neighbourhood.GetNode<CollisionShape3D>("Walkways/FarDeck"));

        AssertThat(Mathf.Abs(_asphalt.Position.Z - kerb.End.Z) <= Seam)
            .OverrideFailureMessage($"the asphalt starts at z {_asphalt.Position.Z}, the kerb ends at {kerb.End.Z}")
            .IsTrue();
        AssertThat(Mathf.Abs(_asphalt.End.Z - farSidewalk.Position.Z) <= Seam)
            .OverrideFailureMessage(
                $"the asphalt ends at z {_asphalt.End.Z}, the far sidewalk starts at {farSidewalk.Position.Z}")
            .IsTrue();
        AssertThat(_asphalt.Size.Z is > 7f and < 8f)
            .OverrideFailureMessage($"the road is {_asphalt.Size.Z} m wide, not about 7.5 m")
            .IsTrue();
    }

    // E2: looking west or east along the street, the asphalt reaches each end hoarding and goes on to the
    // boundary wall behind it, so the band never stops short in view.
    [TestCase]
    public void TheAsphaltRunsAlongTheWholeStreetToTheBoundary()
    {
        var westHoarding = UnionOfMeshes(Body("Fences/EndBarrierWest"));
        var eastHoarding = UnionOfMeshes(Body("Fences/EndBarrierEast"));
        var westWall = NeighbourhoodSolids.BoxOf(_neighbourhood.GetNode<CollisionShape3D>("Boundary/WallWest/Shape"));
        var eastWall = NeighbourhoodSolids.BoxOf(_neighbourhood.GetNode<CollisionShape3D>("Boundary/WallEast/Shape"));

        var span = $"the asphalt x {_asphalt.Position.X} to {_asphalt.End.X}";
        AssertThat(_asphalt.Position.X <= westHoarding.Position.X && _asphalt.End.X >= eastHoarding.End.X)
            .OverrideFailureMessage($"{span} stops short of a hoarding")
            .IsTrue();
        AssertThat(_asphalt.Position.X <= westWall.End.X && _asphalt.End.X >= eastWall.Position.X)
            .OverrideFailureMessage($"{span} stops short of a wall")
            .IsTrue();
    }

    // Keeps: what the player sees is what holds the player. The asphalt's top is the road deck's top, the deck
    // lies between the hoardings under the asphalt, and the deck and the ramp that carries the player up the far
    // sidewalk have every strip of the asphalt's width above them.
    [TestCase]
    public void TheAsphaltIsTheGroundThePlayerWalksOn()
    {
        var deck = NeighbourhoodSolids.BoxOf(_neighbourhood.GetNode<CollisionShape3D>("Walkways/RoadDeck"));
        var ramp = NeighbourhoodSolids.BoxOf(_neighbourhood.GetNode<CollisionShape3D>("Walkways/FarRamp"));

        AssertThat(Mathf.Abs(_asphalt.End.Y - deck.End.Y) <= Seam)
            .OverrideFailureMessage($"the asphalt top is y {_asphalt.End.Y}, the deck top is {deck.End.Y}")
            .IsTrue();
        AssertThat(_asphalt.Position.X <= deck.Position.X && _asphalt.End.X >= deck.End.X)
            .OverrideFailureMessage("the road deck runs beyond the asphalt")
            .IsTrue();
        AssertThat(deck.Position.Z <= _asphalt.Position.Z + Seam && deck.End.Z >= ramp.Position.Z - Seam
                   && ramp.End.Z >= _asphalt.End.Z - Seam)
            .OverrideFailureMessage("a strip of the asphalt has neither the deck nor the ramp under it")
            .IsTrue();
    }

    // Keeps: the kerb is still a 0.15 m line standing on the road's level between the sidewalk and the asphalt,
    // and it has no body, so the player walks over it.
    [TestCase]
    public void TheKerbStillShowsAboveTheAsphaltAndHasNoBody()
    {
        var kerb = Mesh("Kerb");
        var box = WorldBox(kerb);

        AssertThat(kerb.IsVisibleInTree()).OverrideFailureMessage("the kerb is hidden").IsTrue();
        AssertThat(Mathf.Abs(box.Size.Y - KerbHeight) <= Seam)
            .OverrideFailureMessage($"the kerb is {box.Size.Y} m tall, not {KerbHeight} m")
            .IsTrue();
        AssertThat(Mathf.Abs(box.Position.Y - _asphalt.End.Y) <= Seam)
            .OverrideFailureMessage($"the kerb starts at y {box.Position.Y}, the asphalt top is {_asphalt.End.Y}")
            .IsTrue();
        AssertThat(kerb.GetChildCount()).OverrideFailureMessage("the kerb has a body to stop on").IsEqual(0);
    }

    // Keeps: no pack file stands behind any of the 21 boxes, so with the art pack missing they are still there as
    // visible placeholder boxes and still fill the strip from the west end to the east end.
    [TestCase]
    public void TheRoadNeedsNoArtFromThePack()
    {
        var road = SceneNodes.Require(_neighbourhood, "Road");

        AssertThat(SceneNodes.Descendants(road).OfType<ShopArtSlot>().Any())
            .OverrideFailureMessage("a road piece loads pack art")
            .IsFalse();
        foreach (var box in _boxes)
        {
            var material = box.Mesh.SurfaceGetMaterial(0);
            AssertThat(box.Mesh.ResourcePath.StartsWith("res://Assets/"))
                .OverrideFailureMessage($"{box.Name} has a mesh from {box.Mesh.ResourcePath}")
                .IsFalse();
            AssertThat(material.ResourcePath.StartsWith("res://Assets/"))
                .OverrideFailureMessage($"{box.Name} has a material from {material.ResourcePath}")
                .IsFalse();
            AssertThat(box.IsVisibleInTree()).OverrideFailureMessage($"{box.Name} is hidden").IsTrue();
        }

        AssertThat(Mathf.Abs(_asphalt.Position.X - StripWest) <= Seam && Mathf.Abs(_asphalt.End.X - StripEast) <= Seam)
            .OverrideFailureMessage($"the boxes cover x {_asphalt.Position.X} to {_asphalt.End.X}, not the strip")
            .IsTrue();
    }

    private List<MeshInstance3D> Boxes() =>
        Enumerable.Range(0, BoxCount).Select(index => Mesh($"Road/Road_{index:00}")).ToList();

    private Material SharedMaterial() => _boxes[0].Mesh.SurfaceGetMaterial(0);

    // One box meets the next end to end: its far x edge is the next one's near x edge, and the two have the same
    // height, the same top and bottom, the same width and the same z edges.
    private static void AssertBoxesMeet(Aabb west, Aabb east, int index)
    {
        AssertThat(Mathf.Abs(east.Position.X - west.End.X) <= Seam)
            .OverrideFailureMessage(
                $"Road_{index - 1:00} ends at x {west.End.X}, Road_{index:00} starts at {east.Position.X}")
            .IsTrue();
        AssertThat(Mathf.Abs(east.Position.Y - west.Position.Y) <= Seam && Mathf.Abs(east.End.Y - west.End.Y) <= Seam)
            .OverrideFailureMessage($"Road_{index:00} steps in height from Road_{index - 1:00}")
            .IsTrue();
        AssertThat(Mathf.Abs(east.Position.Z - west.Position.Z) <= Seam && Mathf.Abs(east.End.Z - west.End.Z) <= Seam)
            .OverrideFailureMessage($"Road_{index:00} steps in width from Road_{index - 1:00}")
            .IsTrue();
    }

    private MeshInstance3D Mesh(string path) => _neighbourhood.GetNode<MeshInstance3D>(path);

    private Node3D Body(string path) => _neighbourhood.GetNode<Node3D>(path);

    private static Aabb WorldBox(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.GetAabb();

    // The union of every mesh under a fence, such as the hoarding and its cap.
    private static Aabb UnionOfMeshes(Node3D root)
    {
        var meshes = SceneNodes.Descendants(root).OfType<MeshInstance3D>().ToList();
        return meshes.Skip(1).Aggregate(WorldBox(meshes[0]), (box, mesh) => box.Merge(WorldBox(mesh)));
    }
}
