namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Builds the <see cref="IAimModel{T}" /> of a player's crosshair.</summary>
public static class AimModels
{
    /// <summary>Seconds between target scans (20 Hz).</summary>
    public const float ScanInterval = 0.05f;

    public static IAimModel<T> Create<T>(IAimProbe<T> probe)
        where T : class
    {
        return new AimModel<T>(probe);
    }
}
