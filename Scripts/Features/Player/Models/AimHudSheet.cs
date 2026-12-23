using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>The words on the aim HUD.</summary>
public static class AimHudSheet
{
    /// <summary>The key shown beside the prompt of a plain click.</summary>
    public const string ClickKey = "LMB";

    /// <summary>The key shown beside the prompt of what only a Shift-click does.</summary>
    public const string ShiftClickKey = "Shift+LMB";

    /// <summary>Whether the prompt under the crosshair is on screen.</summary>
    public static bool ShowsPrompt(string prompt) => prompt.Length > 0;

    /// <summary>A hint as "Key: action".</summary>
    public static string HintLine(ControlHint hint) => $"{hint.Key}: {hint.Action}";
}
