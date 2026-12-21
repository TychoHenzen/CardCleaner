using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>The words on the aim HUD.</summary>
public static class AimHudSheet
{
    /// <summary>The key shown beside the click prompt.</summary>
    public const string ClickKey = "LMB";

    /// <summary>Whether the prompt under the crosshair is on screen.</summary>
    public static bool ShowsPrompt(string prompt) => prompt.Length > 0;

    /// <summary>A hint as "Key: action".</summary>
    public static string HintLine(ControlHint hint) => $"{hint.Key}: {hint.Action}";
}
