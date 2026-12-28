using Godot;

namespace CardCleaner.Scripts.Features.Automation;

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
