using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     The motion commands: aiming, the navigation path, the walk that holds forward and steers, and using a node.
/// </summary>
[TestSuite]
public class MotionCommandSetTest
{
    private FakeClock _clock = null!;
    private TurningRig _rig = null!;
    private FakeWalk _walk = null!;
    private IMotionPort _motion = null!;
    private ICommandTable _table = null!;

    [BeforeTest]
    public void Setup()
    {
        _clock = new FakeClock();
        _rig = new TurningRig(-0.25f);
        _walk = new FakeWalk(_rig);
        _clock.OnFrame = _walk.Step;
        var session = Substitute.For<ISessionPort>();
        session.TicksMsec.Returns(_ => _walk.Ticks);
        _motion = Substitute.For<IMotionPort>();
        _motion.PlayerPosition.Returns(_ => _walk.Position);
        _motion.Walker.Returns(_walk);
        _motion.PathTo(Arg.Any<Vector3>()).Returns(c => new[] { _walk.Position, c.Arg<Vector3>() });
        _motion.Reading().Returns(_ => new ViewReading(Vector3.Zero, _rig.CameraForward!.Value, null));
        _motion.InteractionScanSeconds.Returns(0.1);
        _motion.PhysicsTicksPerSecond.Returns(60);
        _table = CommandTables.Create();
        var aim = ViewAims.Create(_rig, _clock, _rig.Mouse);
        MotionCommandSet.Register(_table, new MotionRig(_motion, aim, _rig.Mouse, _clock, session));
    }

    [TestCase]
    public async Task LookingAndLookingAtAPointTurnTheViewThereAndDescribeIt()
    {
        var look = await _table.Run("look", new JsonObject { ["yaw"] = 90, ["pitch"] = -20 });
        var at = await _table.Run("look_at", Target(0, 0, 5));

        AssertFloat(look["result"]!["yaw"]!.GetValue<double>()).IsEqualApprox(90, 1);
        AssertFloat(look["result"]!["pitch"]!.GetValue<double>()).IsEqualApprox(-20, 1);
        AssertBool(look["result"]!["pitch_limited"]!.GetValue<bool>()).IsFalse();
        AssertFloat(Math.Abs(at["result"]!["yaw"]!.GetValue<double>())).IsEqualApprox(180, 1);
    }

    [TestCase]
    public async Task ThePathIsListedWithItsLength()
    {
        var reply = await _table.Run("nav_path", Target(3, 0, -4));

        AssertThat(reply.Result()).IsEqual("{\"points\":[[0,0,0],[3,0,-4]],\"length\":5}");
    }

    [TestCase]
    public async Task AWalkHoldsForwardUntilItIsNearAndThenLetsGo()
    {
        var reply = await _table.Run("walk_to", Target(3, 0, -4));

        AssertFloat(reply["result"]!["distance"]!.GetValue<double>()).IsLessEqual(0.5);
        AssertThat(reply["result"]!["waypoints"]!.GetValue<int>()).IsEqual(2);
        AssertBool(_walk.Holding).IsFalse();
        AssertThat(_walk.LastAction).IsEqual(PathWalk.ForwardAction);
    }

    [TestCase]
    public async Task AResetDuringAWalkFailsIt()
    {
        _walk.ResetAfterFrames = 3;

        var moved = await _table.Run("walk_to", Target(3, 0, -4));

        AssertThat(moved.Error()).Contains("the player was moved from");
        AssertBool(_walk.Holding).IsFalse();
    }

    [TestCase]
    public async Task ABlockedOrLateWalkFailsAndStillLetsGo()
    {
        _walk.Speed = 0;
        var blocked = await _table.Run("walk_to", Target(3, 0, -4));
        var args = Target(3, 0, -4);
        args["timeout"] = 1;
        var late = await _table.Run("walk_to", args);

        AssertThat(blocked.Error()).Contains("no progress for 2.5 s");
        AssertThat(late.Error()).Contains("timed out at");
        AssertBool(_walk.Holding).IsFalse();
    }

    [TestCase]
    public async Task WalkingNeedsAPlayerControllerAndAPath()
    {
        _motion.PathTo(Arg.Any<Vector3>()).Returns(Array.Empty<Vector3>());
        var noPath = await _table.Run("walk_to", Target(3, 0, -4));
        _motion.Walker.Returns((IWalkBody?)null);
        var noController = await _table.Run("walk_to", Target(3, 0, -4));
        _motion.PlayerPosition.Returns((Vector3?)null);
        var noPlayer = await _table.Run("walk_to", Target(3, 0, -4));

        AssertThat(noPath.Error()).Contains("no navigation path from");
        AssertThat(noController.Error()).IsEqual("only a PlayerController can walk");
        AssertThat(noPlayer.Error()).IsEqual("no node in the \"player\" group");
    }

    [TestCase]
    public async Task UsingANodeWalksToItAimsWaitsForTheScanAndClicks()
    {
        _motion.Target("pc").Returns(new TargetNode("Node3D", new Vector3(3, 0, -4)));
        _rig.Mouse.Click(Arg.Any<JsonObject>()).Returns(Task.FromResult<JsonNode?>(JsonValue.Create("clicked")));

        var reply = await _table.Run("use", new JsonObject { ["node"] = "pc", ["button"] = "right" });

        AssertThat(reply["result"]!["click"]!.GetValue<string>()).IsEqual("clicked");
        AssertFloat(reply["result"]!["walk"]!["distance"]!.GetValue<double>()).IsLessEqual(1.6);
        AssertThat(_clock.PhysicsFrames).IsEqual(13);
        await _rig.Mouse.Received().Click(Arg.Is<JsonObject>(a => a["button"]!.GetValue<string>() == "right"));
    }

    private static JsonObject Target(float x, float y, float z) => new() { ["target"] = new JsonArray(x, y, z) };
}
