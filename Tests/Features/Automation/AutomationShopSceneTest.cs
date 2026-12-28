using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Shop.Screens;
using CardCleaner.Tests.Scenes;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     The automation commands against the real shop scene, headless: aiming and walking go through the player
///     controller's own mouse look and movement input, and "use" opens the backoffice PC the way a click does.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class AutomationShopSceneTest
{
    private const int WalkClockFactor = 4;

    // Far longer than the 32 steps of 1/240 s that the walk clock lets one frame catch up on.
    private const int StallMilliseconds = 300;

    private AutomationShopRig _rig = null!;

    [BeforeTest]
    public void Setup() => _rig = new AutomationShopRig();

    [AfterTest]
    public void Teardown() => _rig.Dispose();

    [TestCase]
    public async Task LookTurnsThePlayerThroughMouseMotion()
    {
        await Settle();

        var reply = await _rig.Run("look", new JsonObject { ["yaw"] = 90, ["pitch"] = -20 });

        AutomationShopRig.AssertOk(reply);
        var angles = ViewMath.YawPitch(AutomationView.Forward(_rig.Tree.Root.GetCamera3D()));
        AssertFloat(Mathf.Abs(ViewMath.AngleDelta(angles.X, 90))).IsLessEqual(1.01f);
        AssertFloat(angles.Y).IsEqualApprox(-20, 1.01f);
    }

    [TestCase]
    public async Task UnknownCommandAndMissingNodeAreErrorReplies()
    {
        var unknown = await _rig.Run("fly", new JsonObject());
        var missing = await _rig.Run("walk_to", new JsonObject { ["node"] = "/root/Nowhere" });

        AssertThat(unknown["error"]!.GetValue<string>()).Contains("unknown command");
        AssertThat(missing["error"]!.GetValue<string>()).Contains("no node at /root/Nowhere");
    }

    [TestCase]
    public async Task FindByScriptTypeReturnsTheNodesThatCarryThatScript()
    {
        var reply = await _rig.Run("find", new JsonObject { ["type"] = nameof(PlayerController) });

        AutomationShopRig.AssertOk(reply);
        AssertThat(reply["result"]!.AsArray().Select(path => path!.GetValue<string>()).ToList())
            .Contains(_rig.Player.GetPath().ToString());
    }

    [TestCase]
    public void TheAgentIsRegisteredAsAnAutoload()
    {
        // A line outside [autoload] is a plain setting, and the game would never start the agent.
        AssertThat(ProjectSettings.GetSetting("autoload/Automation", "").AsString())
            .IsEqual("*res://Scripts/Features/Automation/AutomationAgent.cs");
    }

    [TestCase(Timeout = 60000)]
    public async Task UseWalksToThePcAndOpensIt()
    {
        await Settle();
        var terminal = _rig.PcTerminal;

        // ASSUMPTION: the walker steers once per process frame, so the clock runs only WalkClockFactor times faster:
        // about two physics steps per headless frame on an idle machine, close to the game's one step per frame. The
        // default factor would move the player a metre or more between two steering corrections.
        JsonNode reply;
        using (FastClock.Start(WalkClockFactor))
            reply = await _rig.Run("use", UseArgs(terminal));

        AssertWalkedToAndOpened(reply, terminal);
    }

    [TestCase(Timeout = 60000)]
    public async Task ASlowFrameDuringTheWalkToThePcDoesNotFailIt()
    {
        await Settle();
        var terminal = _rig.PcTerminal;

        Task<(int Steps, float Meters)>? stall = null;
        JsonNode reply;
        int stepCap;
        using (FastClock.Start(WalkClockFactor))
        {
            stepCap = Engine.MaxPhysicsStepsPerFrame;
            reply = await _rig.RunActingPartway("use", UseArgs(terminal), () => stall = StallOneFrame());
        }

        // The walk met the slow frame: it ran every step the clock allows, farther than 2.5 m between two checks.
        AssertThat(stall != null).OverrideFailureMessage(reply.ToJsonString()).IsTrue();
        var (steps, meters) = await stall!;
        AssertThat(steps).IsEqual(stepCap);
        AssertFloat(meters).IsGreater(2.5f);
        AssertWalkedToAndOpened(reply, terminal);
    }

    private static async Task Settle()
    {
        await WorkshopSceneRig.Settle();
    }

    private static JsonObject UseArgs(Node node) =>
        new() { ["node"] = node.GetPath().ToString(), ["distance"] = 1.2 };

    private void AssertWalkedToAndOpened(JsonNode reply, ScreenTerminal terminal)
    {
        AutomationShopRig.AssertOk(reply);
        AssertFloat(reply["result"]!["walk"]!["distance"]!.GetValue<double>()).IsLessEqual(1.2);
        AssertBool(terminal.IsOpen).IsTrue();
        AssertBool(_rig.Player.ControlEnabled).IsFalse();
    }

    /// <summary>Holds this frame up and reports the physics steps and the ground the player got in the next.</summary>
    private async Task<(int Steps, float Meters)> StallOneFrame()
    {
        var (from, step) = (_rig.Player.GlobalPosition, Engine.GetPhysicsFrames());
        OS.DelayMsec(StallMilliseconds);
        await _rig.Tree.ToSignal(_rig.Tree, SceneTree.SignalName.ProcessFrame);
        return ((int)(Engine.GetPhysicsFrames() - step), _rig.Player.GlobalPosition.DistanceTo(from));
    }
}
