namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>Builds the <see cref="IPlayerLight" /> of a player and holds the shape of its cone.</summary>
public static class PlayerLights
{
    /// <summary>A wide cone, in degrees.</summary>
    public const float SpotAngle = 60.0f;

    /// <summary>Reaches across the cards on the table, in metres.</summary>
    public const float SpotRange = 8.0f;

    public static IPlayerLight Create() => new PlayerLight();
}
