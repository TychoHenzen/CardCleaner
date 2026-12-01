namespace CardCleaner.Scripts.Core.Data;

/// <summary>Where the world ends: a body below <see cref="FallLimitY" /> has fallen out of it.</summary>
public static class WorldLimits
{
    /// <summary>Height in metres below which the player is reset and a fallen item is brought back.</summary>
    public const float FallLimitY = -50f;

    /// <summary>
    ///     Whether a body at height <paramref name="y" /> has fallen out of the world. A NaN height counts as fallen
    ///     too, because no position with it is anywhere in the world.
    /// </summary>
    public static bool HasFallen(float y) => !(y >= FallLimitY);
}
