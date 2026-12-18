using CardCleaner.Scripts.Core.Enumeration;

namespace CardCleaner.Scripts.Core.Data;

/// <summary>The default of each game setting, and which settings the editor may revert to one.</summary>
public static class GameSettingsDefaults
{
    public const float MovementSpeed = 5.0f;
    public const float JumpVelocity = 10.0f;
    public const float MouseSensitivity = 0.1f;
    public const float MinPitch = -80f;
    public const float MaxPitch = 80f;
    public const bool InvertY = false;
    public const LightMode CurrentLightMode = LightMode.Off;
    public const float LightIntensity = 1.5f;

    /// <summary>
    ///     The default of the named setting (a float, a bool or, for the light mode, an int), or null for a name
    ///     that is not a setting.
    /// </summary>
    public static object? For(string property) => property switch
    {
        nameof(MovementSpeed) => MovementSpeed,
        nameof(JumpVelocity) => JumpVelocity,
        nameof(MouseSensitivity) => MouseSensitivity,
        nameof(MinPitch) => MinPitch,
        nameof(MaxPitch) => MaxPitch,
        nameof(InvertY) => InvertY,
        nameof(CurrentLightMode) => (int)CurrentLightMode,
        nameof(LightIntensity) => LightIntensity,
        _ => null
    };
}
