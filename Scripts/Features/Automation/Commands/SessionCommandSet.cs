using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What a state reply reads from the running game.</summary>
public sealed record SessionState(
    string? ScenePath,
    bool Paused,
    string MouseMode,
    Vector2I Window,
    JsonNode? Focus,
    JsonNode? Hovered,
    Vector3? Player,
    ViewReading? View);

/// <summary>The engine calls the session commands make.</summary>
public interface ISessionPort
{
    ulong ProcessFrames { get; }
    double FramesPerSecond { get; }
    string? ScenePath { get; }
    ulong TicksMsec { get; }
    bool Paused { get; set; }
    bool SceneExists(string path);
    Error ChangeScene(string path);
    SessionState State();

    /// <summary>Saves as closing the window does, then quits, after <paramref name="seconds" />.</summary>
    void QuitAfter(double seconds, int code);
}

/// <summary>Session commands: liveness, waiting, scene changes, a state summary and quitting.</summary>
public static class SessionCommandSet
{
    private const double MaxWaitSeconds = 600;
    private const int SceneSettleFrames = 3;

    // Quit on a later frame so the reply reaches the client first.
    private const double QuitDelaySeconds = 0.2;

    public static void Register(ICommandTable table, IFrameClock clock, ISessionPort session)
    {
        table.Add(new AutomationCommand("ping", "-> frame, fps, scene",
            _ => Task.FromResult<JsonNode?>(Ping(session))));
        table.Add(new AutomationCommand("wait", "{frames?: n, seconds?: s} waits; seconds are real time",
            args => Wait(clock, session, args)));
        table.Add(new AutomationCommand("scene", "{path: res://...tscn} changes scene and waits until it is ready",
            args => ChangeScene(clock, session, args)));
        table.Add(new AutomationCommand("state",
            "-> scene, paused, mouse mode, window size, player position and view, focused control",
            _ => Task.FromResult<JsonNode?>(State(session))));
        table.Add(new AutomationCommand("pause", "{paused: bool} pauses or resumes the scene tree",
            args => SetPaused(clock, session, args)));
        table.Add(new AutomationCommand("quit", "{code?: n} quits the game after replying",
            args => Quit(clock, session, args)));
    }

    private static JsonNode Ping(ISessionPort session) => new JsonObject
    {
        ["frame"] = session.ProcessFrames,
        ["fps"] = session.FramesPerSecond,
        ["scene"] = session.ScenePath
    };

    private static async Task<JsonNode?> Wait(IFrameClock clock, ISessionPort session, JsonObject args)
    {
        var frames = (int)args.Number("frames", 0);
        var seconds = Math.Clamp(args.Number("seconds", 0), 0, MaxWaitSeconds);
        await FrameWaits.Frames(clock, frames);
        var until = session.TicksMsec + (ulong)(seconds * 1000);
        while (session.TicksMsec < until)
            await clock.NextFrame();
        return Ping(session);
    }

    private static async Task<JsonNode?> ChangeScene(IFrameClock clock, ISessionPort session, JsonObject args)
    {
        var path = args.RequiredString("path");
        if (!session.SceneExists(path))
            throw new AutomationException($"no scene at {path}");
        var error = session.ChangeScene(path);
        if (error != Error.Ok)
            throw new AutomationException($"ChangeSceneToFile({path}) returned {error}");
        await FrameWaits.Frames(clock, SceneSettleFrames);
        return Ping(session);
    }

    private static JsonObject State(ISessionPort session)
    {
        var read = session.State();
        var state = new JsonObject
        {
            ["scene"] = read.ScenePath,
            ["paused"] = read.Paused,
            ["mouse_mode"] = read.MouseMode,
            ["window"] = AutomationJson.Of(read.Window),
            ["focus"] = read.Focus,
            ["hovered"] = read.Hovered
        };
        if (read.Player is { } player)
            state["player"] = AutomationJson.Of(player);
        if (read.View is { } view)
            state["view"] = ViewMath.Describe(view);
        return state;
    }

    private static async Task<JsonNode?> SetPaused(IFrameClock clock, ISessionPort session, JsonObject args)
    {
        session.Paused = args.Flag("paused", true);
        await clock.NextFrame();
        return session.Paused;
    }

    private static async Task<JsonNode?> Quit(IFrameClock clock, ISessionPort session, JsonObject args)
    {
        var code = (int)args.Number("code", 0);
        session.QuitAfter(QuitDelaySeconds, code);
        await clock.NextFrame();
        return code;
    }
}
