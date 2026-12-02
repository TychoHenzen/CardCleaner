namespace CardCleaner.Scripts.Features.SaveSlots.Services;

/// <summary>
///     Saves the game into the active slot on request, for the pause menu's Save button.
/// </summary>
public interface ISaveGameCommand
{
    /// <summary>
    ///     Writes the active slot now. Returns false when the write failed, there is no store to write to, or the
    ///     slot's save did not load.
    /// </summary>
    bool ManualSave();
}
