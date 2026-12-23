namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>The rules of the view moving from the player's eyes to the PC screen.</summary>
public static class ScreenFocus
{
    /// <summary>Seconds the view takes to move to the screen when the PC opens.</summary>
    public const float Seconds = 0.35f;

    /// <summary>True when the screen camera can start at the player's camera and move to its own pose.</summary>
    public static bool CanMove(bool hasPreviousCamera, bool previousCameraAlive, bool screenCameraInTree) =>
        hasPreviousCamera && previousCameraAlive && screenCameraInTree;

    /// <summary>The error for a link that is not under a terminal or has no desktop.</summary>
    public static string MisplacedMessage(string name) =>
        $"{name} must be a child of a ScreenTerminal and needs a Desktop";
}
