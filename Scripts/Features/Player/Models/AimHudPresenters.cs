namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Builds the <see cref="IAimHudPresenter" /> of an aim HUD.</summary>
public static class AimHudPresenters
{
    public static IAimHudPresenter Create() => new AimHudPresenter();
}
