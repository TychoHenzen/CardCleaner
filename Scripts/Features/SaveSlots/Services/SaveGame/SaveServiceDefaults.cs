using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The defaults of <see cref="GameSaveService" />'s exports and what an interval that cannot run becomes.
/// </summary>
internal static class SaveServiceDefaults
{
    internal const float AutoSaveInterval = 10.0f;
    internal const bool AutoLoadOnStart = true;

    /// <summary>
    ///     The default of the named export (a float or a bool), or null for a name that is not one, so the editor
    ///     offers a revert for exactly those.
    /// </summary>
    internal static object? For(string property) => property switch
    {
        nameof(AutoSaveInterval) => AutoSaveInterval,
        nameof(AutoLoadOnStart) => AutoLoadOnStart,
        _ => null
    };

    /// <summary>
    ///     The interval the autosave timer runs at: <paramref name="requested" />, or the default when it is zero or
    ///     less, because a Godot timer needs a wait time above zero.
    /// </summary>
    internal static float Interval(float requested)
    {
        if (requested > 0)
            return requested;

        ILog.Print($"AutoSaveInterval was <= 0, reset to default: {AutoSaveInterval}s");
        return AutoSaveInterval;
    }
}
