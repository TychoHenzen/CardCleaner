using System.Threading.Tasks;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Geometry-level walkability of the shop: a player capsule swept along routes must fit and stay
/// supported inside the shop and be stopped by solid walls and the street boundary.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopSceneWalkTest
{
    private Node3D _shop = null!;
    private ShopSceneProbe _probe = null!;
    private Vector3 _spawn;

    [BeforeTest]
    public async Task Setup()
    {
        _shop = ShopSceneServices.Instantiate();

        // The sweeps move a capsule through the level, so the live body must not be in the way.
        var player = ShopScenePlayer.Sideline(_shop);
        _spawn = player.Position;
        var shape = (CapsuleShape3D)player.GetNode<CollisionShape3D>("CollisionShape3D").Shape;
        _probe = new ShopSceneProbe(_shop, shape);

        AddNode(_shop);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void CapsuleCanSweepEveryRouteBetweenTheAreas()
    {
        AssertBool(_probe.CanWalk(ShopSceneProbe.StorefrontToStorage)).IsTrue();
        AssertBool(_probe.CanWalk(ShopSceneProbe.StorageToBackoffice)).IsTrue();
        AssertBool(_probe.CanWalk(ShopSceneProbe.BackofficeToStorefront)).IsTrue();
    }

    [TestCase]
    public void StorefrontEntranceIsOpen()
    {
        AssertBool(_probe.CanWalk([new Vector2(_spawn.X, _spawn.Z), new Vector2(6.05f, 11.5f)])).IsTrue();
    }

    [TestCase]
    public void StreetOutsideTheEntranceIsFlooredAndClosedByWallsThePlayerSees()
    {
        // Out of the entrance, over the sidewalk and across the kerb onto the road: nothing invisible stops the player.
        AssertBool(_probe.CanWalk([new Vector2(6.05f, 9f), new Vector2(6.05f, 15.2f)])).IsTrue();
        AssertBool(_probe.CanWalk([new Vector2(4f, 15.2f), new Vector2(4f, 19f)])).IsTrue();
        // Along the sidewalk to each end of the street, where a hoarding stands across it (x -30 and x 39).
        AssertBool(_probe.CanWalk([new Vector2(6.05f, 13f), new Vector2(-29f, 13f)])).IsTrue();
        AssertBool(_probe.CanWalk([new Vector2(-29f, 13f), new Vector2(-30.4f, 13f)])).IsFalse();
        AssertBool(_probe.CanWalk([new Vector2(6.05f, 13f), new Vector2(38f, 13f)])).IsTrue();
        AssertBool(_probe.CanWalk([new Vector2(38f, 13f), new Vector2(39.4f, 13f)])).IsFalse();
    }

    [TestCase]
    public void AreasAreNotReachableThroughSolidWalls()
    {
        AssertBool(_probe.CanWalk([new Vector2(6f, 4f), new Vector2(6f, -4f)])).IsFalse();
        AssertBool(_probe.CanWalk([new Vector2(14f, 6f), new Vector2(18f, 6f)])).IsFalse();
    }

    [TestCase]
    public void RoadDoorRouteReachesTheDeliveryPointAndTheBackoffice()
    {
        var delivery = _shop.GetNode<Marker3D>("World/Markers/DeliveryPoint").GlobalPosition;

        AssertBool(_probe.CanWalk([new Vector2(18.05f, 15f), new Vector2(18.05f, 10f),
            new Vector2(delivery.X, delivery.Z)])).IsTrue();
        AssertBool(_probe.CanWalk([new Vector2(delivery.X, delivery.Z), new Vector2(20f, -4f),
            new Vector2(12f, -4f)])).IsTrue();
    }
}
