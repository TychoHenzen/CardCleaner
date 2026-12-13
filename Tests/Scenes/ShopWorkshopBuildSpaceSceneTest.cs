using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Workshop.Components;
using Godot;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The warehouse workshop sits far from the shop without overlapping it, the build rooms lie to the right of
/// the cabinet and the ordering rooms to its left, and the production player can walk from the portal entry
/// through every room and hallway around the cabinet and the terminal.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopWorkshopBuildSpaceSceneTest
{
    // Above the arcade's floor, not above the world's: the arcade lies below the street, under a solid ceiling.
    private const float PlayerStartHeight = 1.2f;
    private const int ClearanceCells = 4;
    private const float MaxHeightVariation = 0.05f;
    private const float MaxAirborneShare = 0.01f;
    // How far below the arcade floor the player may get before it counts as having fallen.
    private const float FallMargin = 1f;
    private const float MinimumDistanceFromShop = 30f;
    private const int MaxSettleSteps = 120;
    private const int SettledSteps = 3;
    private const float SettledHeightChange = 0.0005f;

    private Node3D _shop = null!;
    private Node3D _workshop = null!;
    private WorkshopGrid _grid = null!;
    private CharacterBody3D _player = null!;
    private float _lowest = float.MaxValue;
    private float _highest = float.MinValue;
    private int _airborneFrames;
    private int _frames;
    private FastClock? _clock;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        _workshop = _shop.GetNode<Node3D>("World/Workshop");
        _grid = _workshop.GetNode<WorkshopGrid>("WorkshopGrid");
        _player = _shop.GetNode<CharacterBody3D>("Player");

        // The test scene is not the current scene, so hand the scene-owned settings to the player directly.
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<IGameSettings>(_shop.GetNode<GameSettings>("Services/GameSettings"));

        AddNode(_shop);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public void Teardown()
    {
        Input.ActionRelease("ui_up");
        _clock?.Dispose();
        TestServices.Reset();
    }

    [TestCase]
    public void BuildRoomsLieRightOfTheCabinetAndOrderingRoomsLeftOfIt()
    {
        var cabinet = _workshop.GetNode<Node3D>("Cabinet").GlobalPosition;

        foreach (var name in new[] { "BuildRoomA", "BuildRoomB", "BuildHallC", "EastHall" })
            AssertBool(Section(name).X > cabinet.X).IsTrue();
        foreach (var name in new[] { "OrderOffice", "DeliveryBay" })
            AssertBool(Section(name).X < cabinet.X).IsTrue();
    }

    [TestCase]
    public void WorkshopIsFarFromTheShopAndOverlapsNoShopGeometry()
    {
        var floor = _grid.GetNode<MeshInstance3D>("Floor/Mesh");
        var ceiling = _grid.GetNode<MeshInstance3D>("Ceiling/Mesh");
        var bounds = WorldBounds(floor).Merge(WorldBounds(ceiling));
        var shopMeshes = _shop.FindChildren("*", nameof(MeshInstance3D), true, false)
            .OfType<MeshInstance3D>()
            .Where(m => !_workshop.IsAncestorOf(m) && m.Mesh != null);

        AssertBool(bounds.Position.X - _player.GlobalPosition.X > MinimumDistanceFromShop).IsTrue();
        foreach (var mesh in shopMeshes)
            AssertBool(bounds.Intersects(WorldBounds(mesh))).IsFalse();
    }

    [TestCase]
    public void EverySectionIsReachableFromTheEntryAroundTheProps()
    {
        var paths = new WorkshopGridPaths(_grid, ClearanceCells, WorkshopGridPaths.SolidProps(_workshop, _grid));
        var reachable = paths.ReachableFrom(paths.CellOf(_workshop.GetNode<Node3D>("WorkshopEntry").GlobalPosition));

        foreach (var marker in Sections())
            AssertBool(reachable.Contains(paths.CellOf(marker.GlobalPosition))).IsTrue();
    }

    [TestCase]
    public async Task PlayerWalksFromTheEntryThroughEverySectionWithoutFalling()
    {
        // The game's physics step, more steps per real second: the long route would otherwise run in real time.
        _clock = FastClock.Start();
        var entry = _workshop.GetNode<Node3D>("WorkshopEntry").GlobalPosition;
        var floorY = _workshop.GlobalPosition.Y;
        _player.GlobalPosition = new Vector3(entry.X, floorY + PlayerStartHeight, entry.Z);
        await Settle();
        AssertThat(_player.GlobalPosition.Y < floorY + PlayerStartHeight)
            .OverrideFailureMessage($"the player settled at {_player.GlobalPosition.Y:F2}, not on the arcade floor")
            .IsTrue();

        var paths = new WorkshopGridPaths(_grid, ClearanceCells, WorkshopGridPaths.SolidProps(_workshop, _grid));
        var here = paths.CellOf(_player.GlobalPosition);
        var pending = Sections().ToList();
        while (pending.Count > 0)
        {
            var next = pending.OrderBy(m => paths.CellOf(m.GlobalPosition).DistanceSquaredTo(here)).First();
            pending.Remove(next);
            var target = paths.CellOf(next.GlobalPosition);
            var route = paths.ShortestPath(here, target);
            AssertThat(route.Count).IsGreater(0);
            foreach (var waypoint in paths.StraightenPath(route))
                await WalkAndAssert(paths.WorldXz(waypoint));
            here = target;
        }

        GD.Print($"[workshop-walk] frames {_frames}, airborne {_airborneFrames}, y {_lowest:F3}..{_highest:F3}");
        AssertBool(_highest - _lowest < MaxHeightVariation).IsTrue();
        AssertBool(_airborneFrames <= _frames * MaxAirborneShare).IsTrue();
    }

    private Vector3 Section(string name) => _grid.GetNode<Node3D>($"Sections/{name}").GlobalPosition;

    private System.Collections.Generic.IEnumerable<Marker3D> Sections() =>
        _grid.GetNode("Sections").GetChildren().OfType<Marker3D>();

    private static Aabb WorldBounds(MeshInstance3D mesh)
    {
        return mesh.GlobalTransform * mesh.Mesh.GetAabb();
    }

    private async Task WalkAndAssert(Vector2 waypoint)
    {
        var walk = await PlayerWalker.WalkTo(_player, waypoint);

        AssertBool(walk.Arrived).IsTrue();
        AssertBool(_player.GlobalPosition.Y > _workshop.GlobalPosition.Y - FallMargin).IsTrue();
        _lowest = Mathf.Min(_lowest, walk.MinY);
        _highest = Mathf.Max(_highest, walk.MaxY);
        _airborneFrames += walk.AirborneFrames;
        _frames += walk.Frames;
    }

    // The player drops from PlayerStartHeight onto the floor. A fixed count of physics steps is not enough: at the
    // game's 1/60 s step, 10 steps left it still falling when the first walk started. IsOnFloor reports the last
    // MoveAndSlide, from before the move, so the wait steps at least once and then wants the height to hold.
    private async Task Settle()
    {
        var still = 0;
        var lastY = float.NaN;
        for (var step = 0; step < MaxSettleSteps && still < SettledSteps; step++)
        {
            await ISceneRunner.SyncPhysicsFrame;
            var y = _player.GlobalPosition.Y;
            still = _player.IsOnFloor() && Mathf.Abs(y - lastY) < SettledHeightChange ? still + 1 : 0;
            lastY = y;
        }

        AssertInt(still).OverrideFailureMessage($"The player did not land within {MaxSettleSteps} physics steps")
            .IsEqual(SettledSteps);
    }
}
