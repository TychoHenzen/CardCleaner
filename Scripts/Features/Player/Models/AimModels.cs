namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Builds the <see cref="IAimModel{T}" /> of a player's crosshair.</summary>
public static class AimModels
{
    /// <param name="probe">Answers for the targets.</param>
    /// <param name="scanInterval">Seconds between target scans.</param>
    public static IAimModel<T> Create<T>(IAimProbe<T> probe, float scanInterval)
        where T : class
    {
        return new AimModel<T>(probe, scanInterval);
    }
}
