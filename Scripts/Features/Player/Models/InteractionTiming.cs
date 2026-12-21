namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>How often the player's interaction ray scans for what it points at.</summary>
public static class InteractionTiming
{
    /// <summary>Seconds between target scans (20 Hz). A click only reaches what the last scan picked.</summary>
    public const float RaycastInterval = 0.05f;
}
