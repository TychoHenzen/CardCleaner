using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Tests.Scenes;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     How a <c>walk_to</c> ends in the real shop scene, headless and at the game's own clock: there, reset by the
///     player controller, blocked, or out of time.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class AutomationWalkSceneTest
{
    private AutomationShopRig _rig = null!;

    [BeforeTest]
    public void Setup() => _rig = new AutomationShopRig();

    [AfterTest]
    public void Teardown() => _rig.Dispose();

    [TestCase(Timeout = 60000)]
    public async Task AWalkAtTheGamesOwnClockReachesThePc()
    {
        await WorkshopSceneRig.Settle();

        var reply = await _rig.Run("walk_to", WalkArgs());

        AutomationShopRig.AssertOk(reply);
        AssertFloat(reply["result"]!["distance"]!.GetValue<double>()).IsLessEqual(1.2);
    }

    [TestCase(Timeout = 60000)]
    public async Task AFallOutOfTheWorldDuringAWalkFailsItAsATeleport()
    {
        await WorkshopSceneRig.Settle();

        var reply = await _rig.RunActingPartway("walk_to", WalkArgs(),
            () => _rig.Player.GlobalPosition += Vector3.Down * 100f);

        AssertError(reply, "the player was moved from");
        // The player controller's out-of-bounds handling brought the player back.
        AssertFloat(_rig.Player.GlobalPosition.Y).IsGreater(0f);
    }

    [TestCase(Timeout = 60000)]
    public async Task AResetThatMovesThePlayerOnlyAShortWayDuringAWalkFailsItAsATeleport()
    {
        await WorkshopSceneRig.Settle();

        // The stuck handling asks the reset service for this; the last safe position lies close behind the player.
        var wasReset = false;
        var meters = 0f;
        var reply = await _rig.RunActingPartway("walk_to", WalkArgs(), () =>
        {
            var from = _rig.Player.GlobalPosition;
            wasReset = TestServices.Resolver.Get<IPlayerResetService>().ResetPlayerToSafety();
            meters = _rig.Player.GlobalPosition.DistanceTo(from);
        });

        AssertBool(wasReset).IsTrue();
        AssertFloat(meters).IsLess(2.5f);
        AssertError(reply, "the player was moved from");
    }

    [TestCase(Timeout = 60000)]
    public async Task AWalkOfAPlayerWhoStopsMovingFailsAsBlocked()
    {
        await WorkshopSceneRig.Settle();

        var reply = await _rig.RunActingPartway("walk_to", WalkArgs(), () => _rig.Player.ControlEnabled = false);

        AssertError(reply, "blocked at");
        AssertError(reply, "no progress for 2.5 s");
    }

    [TestCase(Timeout = 60000)]
    public async Task AWalkThatRunsOutOfTimeFails()
    {
        await WorkshopSceneRig.Settle();
        var args = WalkArgs();
        args["timeout"] = 0.5;

        var reply = await _rig.Run("walk_to", args);

        AssertError(reply, "timed out at");
    }

    private JsonObject WalkArgs() => new() { ["node"] = _rig.PcTerminal.GetPath().ToString(), ["stop"] = 1.2 };

    private static void AssertError(JsonNode reply, string part) =>
        AssertThat(reply["error"]?.GetValue<string>() ?? reply.ToJsonString()).Contains(part);
}
