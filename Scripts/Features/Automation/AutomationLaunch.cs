using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     Whether this run was started for automation (<c>-- --automation-port=N</c>, see tools/e2e/README.md). An
///     automated run lives on a hidden desktop, so nothing in it may grab the user's real mouse.
/// </summary>
public static class AutomationLaunch
{
    /// <summary>
    ///     The requested port, or null when the run is not automated.
    /// </summary>
    public static int? Port { get; } =
        AutomationLaunchRules.RequestedPort(OS.IsDebugBuild(), OS.GetCmdlineUserArgs());

    public static bool Requested => Port != null;

    /// <summary>
    ///     The mouse mode to hand the engine, see <see cref="AutomationLaunchRules.KeepsPointerVisible" />.
    /// </summary>
    public static Input.MouseModeEnum SafeMouseMode(Input.MouseModeEnum wanted) =>
        AutomationLaunchRules.KeepsPointerVisible(Requested, wanted == Input.MouseModeEnum.Hidden)
            ? Input.MouseModeEnum.Visible
            : wanted;
}
