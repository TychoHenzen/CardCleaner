namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Builds the <see cref="IPlayerMotion" /> of a player.</summary>
public static class PlayerMotions
{
    public static IPlayerMotion Create() => new PlayerMotion();
}
