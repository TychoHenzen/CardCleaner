using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls of the session commands: frame counters, scenes, pause, state and quitting.</summary>
public sealed class CoreCommands(Node host) : ISessionPort
{
    public ulong ProcessFrames => Engine.GetProcessFrames();

    public double FramesPerSecond => Engine.GetFramesPerSecond();

    public string? ScenePath => Tree.CurrentScene?.SceneFilePath;

    public ulong TicksMsec => Time.GetTicksMsec();

    public bool Paused
    {
        get => Tree.Paused;
        set => Tree.Paused = value;
    }

    private SceneTree Tree => host.GetTree();

    public bool SceneExists(string path) => ResourceLoader.Exists(path);

    public Error ChangeScene(string path) => Tree.ChangeSceneToFile(path);

    public SessionState State()
    {
        var viewport = Tree.Root;
        return new SessionState(ScenePath, Paused, Input.MouseMode.ToString(), viewport.Size,
            VariantJson.ToJson(viewport.GuiGetFocusOwner()), VariantJson.ToJson(viewport.GuiGetHoveredControl()),
            AutomationView.FindPlayer(Tree)?.GlobalPosition, AutomationView.Reading(Tree));
    }

    public void QuitAfter(double seconds, int code) =>
        Tree.CreateTimer(seconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true)
            .Timeout += () => CloseAndQuit(Tree.Root, () => Tree.Quit(code));

    // Closing the window sends every node this request before the game quits, and the shop saves on it
    // (GameSaveService), so a quit from the client saves the shop the same way. A test passes its own root and quit.
    internal static void CloseAndQuit(Node root, System.Action quit)
    {
        root.PropagateNotification((int)Node.NotificationWMCloseRequest);
        quit();
    }
}
