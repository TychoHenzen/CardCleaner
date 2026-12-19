namespace CardCleaner.Scripts.Features.Pause.Models;

/// <summary>Builds the pause model. A separate class so the controller never names the model class.</summary>
public static class PauseModels
{
    public static IPauseModel Create() => new PauseModel();
}
