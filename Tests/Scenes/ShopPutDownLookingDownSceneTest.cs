using System.Threading.Tasks;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     Q sets the front item down in front of the player however far down they look (#692). On open shop floor the
///     player looks down as far as the camera goes, at their own feet, and presses Q holding a booster pack and then a
///     cardboard box: each comes to rest on the floor in front of them, wholly outside their body, and the player does
///     not move. The box case repeats at moderate downward looks, and a look straight ahead still sets an item down
///     1.5 m ahead.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPutDownLookingDownSceneTest
{
    // A spot in the storefront with nothing within 2 m of it towards +X (ShopPutDownAtWallSceneTest).
    private const float OpenX = 5f;
    private const float OpenZ = 9f;

    // The lowest pitch the camera goes to, in degrees (GameSettings.MinPitch): 80 degrees below level.
    private const float LowestPitch = -80f;

    // The radius of the player's capsule (Scenes/Components/player.tscn): nothing set down may lie within it of
    // the player's upright centre line.
    private const float BodyRadius = 0.5f;

    // How far the player may move: the test is that they do not visibly slide (#692).
    private const float MovedMost = 0.05f;

    // How far a body at rest may lie off the floor, and how far its up may lean from straight up.
    private const float FloorSlop = 0.02f;
    private const float Upright = 0.99f;

    // Just in front of the player: past the body, within a short step of it.
    private const float NearestAhead = BodyRadius;
    private const float FarthestAhead = 2f;

    private PutDownRig _rig = null!;
    private FastClock? _clock;

    [BeforeTest]
    public async Task Setup()
    {
        _clock = FastClock.Start();
        _rig = PutDownRig.Load();
        AddNode(_rig.Shop);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public async Task Teardown()
    {
        _clock?.Dispose();
        await _rig.Unload();
        TestServices.Reset();
    }

    [TestCase]
    public async Task E1_QAtTheLowestPitchLeavesTheBoosterPackOnTheFloorInFrontOfThePlayer()
    {
        var pack = _rig.Order("booster");
        var stood = await StandLookingDown(LowestPitch);
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();

        _rig.PressQ();

        await PutDownRig.ComeToRest(pack);
        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertClearOnTheFloorAhead(pack, stood);
    }

    [TestCase]
    public async Task E2_QAtTheLowestPitchLeavesTheCardboardBoxStandingOnTheFloorInFrontOfThePlayer()
    {
        var box = _rig.Order("cardboard_box");
        var stood = await StandLookingDown(LowestPitch);
        AssertBool(_rig.Hand.TryTake(box)).IsTrue();

        _rig.PressQ();

        await PutDownRig.ComeToRest(box);
        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertClearOnTheFloorAhead(box, stood);
        AssertThat(box.GlobalBasis.Y.Dot(Vector3.Up)).IsGreater(Upright);
    }

    // Design decision 4: an item set down with Q never lands inside the player, whatever the pitch.
    [TestCase(-20f)]
    [TestCase(-45f)]
    [TestCase(-65f)]
    public async Task AtAnyDownwardLookTheBoxIsSetDownClearOfThePlayer(float pitch)
    {
        var box = _rig.Order("cardboard_box");
        var stood = await StandLookingDown(pitch);
        AssertBool(_rig.Hand.TryTake(box)).IsTrue();

        _rig.PressQ();

        await PutDownRig.ComeToRest(box);
        AssertClearOnTheFloorAhead(box, stood);
    }

    // Keeps: looking straight ahead in open space, Q sets the item down 1.5 m ahead.
    [TestCase]
    public async Task LookingStraightAheadQStillSetsTheItemDownOneAndAHalfMetresAhead()
    {
        var pack = _rig.Order("booster");
        await StandLookingDown(0f);
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();
        var expected = _rig.Eye + _rig.Ahead * 1.5f;

        _rig.PressQ();

        AssertBool(pack.GlobalPosition.DistanceTo(expected) < 0.001f)
            .OverrideFailureMessage($"Q let the pack go at {pack.GlobalPosition}, expected {expected}").IsTrue();
    }

    // Stands the player on open floor looking along +X, tilted to the pitch (degrees, down is negative): the view
    // the player controller gives with its head pitched. Returns where they stand.
    private async Task<Vector3> StandLookingDown(float pitchDegrees)
    {
        var pitch = Mathf.DegToRad(pitchDegrees);
        await _rig.Stand(OpenX, OpenZ, eye => eye + new Vector3(Mathf.Cos(pitch), Mathf.Sin(pitch), 0f));
        return _rig.Player.GlobalPosition;
    }

    private void AssertClearOnTheFloorAhead(RigidBody3D body, Vector3 stood)
    {
        var moved = _rig.Player.GlobalPosition.DistanceTo(stood);
        AssertBool(moved <= MovedMost).OverrideFailureMessage($"the player was shoved {moved} m").IsTrue();

        var bounds = PutDownRig.Bounds(body);
        var found = $"{body.Name} rests at {body.GlobalPosition}, from {bounds.Position} to {bounds.End}";
        AssertBool(Mathf.Abs(bounds.Position.Y) < FloorSlop)
            .OverrideFailureMessage($"not on the floor: {found}").IsTrue();

        // The ground the item covers, seen from above, and the nearest point of it to the player's centre line.
        var from = new Vector2(stood.X, stood.Z);
        var low = new Vector2(bounds.Position.X, bounds.Position.Z);
        var high = new Vector2(bounds.End.X, bounds.End.Z);
        var nearest = from.Clamp(low, high).DistanceTo(from);
        AssertBool(nearest >= BodyRadius)
            .OverrideFailureMessage($"within {nearest} m of the player's centre line, inside their body: {found}")
            .IsTrue();

        var offset = new Vector2(body.GlobalPosition.X, body.GlobalPosition.Z) - from;
        var heading = new Vector2(_rig.Ahead.X, _rig.Ahead.Z).Normalized();
        var ahead = offset.Dot(heading);
        AssertBool(ahead > NearestAhead && ahead < FarthestAhead && offset.Normalized().Dot(heading) > 0.9f)
            .OverrideFailureMessage($"not just in front of the player: {found}").IsTrue();
    }
}
