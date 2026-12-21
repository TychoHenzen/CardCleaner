using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The session commands' replies and the engine calls they make.</summary>
[TestSuite]
public class SessionCommandSetTest
{
    private FakeClock _clock = null!;
    private ISessionPort _session = null!;
    private ICommandTable _table = null!;

    [BeforeTest]
    public void Setup()
    {
        _clock = new FakeClock();
        _session = Substitute.For<ISessionPort>();
        _session.ScenePath.Returns("res://a.tscn");
        _session.ProcessFrames.Returns(12UL);
        _session.FramesPerSecond.Returns(60);
        _table = CommandTables.Create();
        SessionCommandSet.Register(_table, _clock, _session);
    }

    [TestCase]
    public async Task PingAndHelpReply()
    {
        var ping = await _table.Run("ping");
        var help = await _table.Run("help");

        AssertThat(ping.Result()).IsEqual("{\"frame\":12,\"fps\":60,\"scene\":\"res://a.tscn\"}");
        AssertThat(help["result"]!["quit"]!.GetValue<string>()).Contains("quits the game");
        AssertThat((await _table.Run("fly")).Error()).IsEqual("unknown command \"fly\"; try \"help\"");
    }

    [TestCase]
    public async Task WaitPassesTheFramesThenTheSecondsOfRealTime()
    {
        ulong now = 0;
        _session.TicksMsec.Returns(_ => now);
        _clock.OnFrame = () => now += 400;

        await _table.Run("wait", new JsonObject { ["frames"] = 2, ["seconds"] = 1 });

        AssertThat(_clock.Frames).IsEqual(5);
    }

    [TestCase]
    public async Task SceneChecksThePathAndTheErrorBeforeItWaits()
    {
        var missing = await _table.Run("scene", new JsonObject { ["path"] = "res://no.tscn" });
        _session.SceneExists(Arg.Any<string>()).Returns(true);
        _session.ChangeScene("res://b.tscn").Returns(Error.CantOpen);
        var failed = await _table.Run("scene", new JsonObject { ["path"] = "res://b.tscn" });
        _session.ChangeScene("res://b.tscn").Returns(Error.Ok);
        var ok = await _table.Run("scene", new JsonObject { ["path"] = "res://b.tscn" });

        AssertThat(missing.Error()).IsEqual("no scene at res://no.tscn");
        AssertThat(failed.Error()).IsEqual("ChangeSceneToFile(res://b.tscn) returned CantOpen");
        AssertBool(ok["ok"]!.GetValue<bool>()).IsTrue();
        AssertThat(_clock.Frames).IsEqual(3);
    }

    [TestCase]
    public async Task StateLeavesOutAMissingPlayerAndView()
    {
        _session.State().Returns(new SessionState("res://a.tscn", true, "Visible", new Vector2I(4, 3), null,
            AutomationJson.NodeAt("/root/b", "Button"), null, null));

        var bare = await _table.Run("state");

        AssertThat(bare.Result()).IsEqual(
            "{\"scene\":\"res://a.tscn\",\"paused\":true,\"mouse_mode\":\"Visible\",\"window\":[4,3],"
            + "\"focus\":null,\"hovered\":{\"node\":\"/root/b\",\"type\":\"Button\"}}");
    }

    [TestCase]
    public async Task StateDescribesThePlayerAndTheViewWhenThereAreSome()
    {
        var hit = new ViewHit(AutomationJson.Unplaced("Wall"), new Vector3(0, 0, -5));
        _session.State().Returns(new SessionState(null, false, "Captured", new Vector2I(4, 3), null, null,
            new Vector3(1, 2, 3), new ViewReading(Vector3.Zero, Vector3.Left, hit)));

        var reply = await _table.Run("state");

        AssertThat(reply["result"]!["player"]!.ToJsonString()).IsEqual("[1,2,3]");
        AssertThat(reply["result"]!["view"]!.ToJsonString()).IsEqual(
            "{\"camera\":[0,0,0],\"yaw\":90,\"pitch\":0,\"looking_at\":{\"type\":\"Wall\"},\"hit\":[0,0,-5]}");
    }

    [TestCase]
    public async Task PauseSetsTheTreeAndQuitRepliesBeforeItQuits()
    {
        _session.Paused.Returns(true);

        var paused = await _table.Run("pause");
        var quit = await _table.Run("quit", new JsonObject { ["code"] = 2 });

        _session.Received().Paused = true;
        AssertThat(paused.Result()).IsEqual("true");
        _session.Received().QuitAfter(0.2, 2);
        AssertThat(quit.Result()).IsEqual("2");
    }
}
