using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The save and load of the active slot's file, with the one rule that guards it: a slot whose save did not load
///     (it was refused, or the load threw) is not written, so the fresh or partly loaded scene never replaces its
///     file. <see cref="GameSaveService" /> gives it the scene's payload and takes the loaded one.
/// </summary>
internal sealed class SlotSession
{
    private IActiveSaveSlot? _activeSlot;
    private SlotStore? _store;

    // The key of a slot whose save did not load.
    private string? _unloadedSlot;

    /// <summary>Sets the store unless one is set already, so the seam collaborators of a test stay.</summary>
    internal void ProvideStore(SlotStore store) => _store ??= store;

    /// <summary>Sets the active slot unless one is set already, so the seam collaborators of a test stay.</summary>
    internal void ProvideSlot(IActiveSaveSlot slot) => _activeSlot ??= slot;

    /// <summary>
    ///     Writes <paramref name="capture" />'s payload to the active slot. False, and nothing written, when the slot
    ///     files are not provided yet, the slot did not load, the payload cannot be made or the store refuses it.
    /// </summary>
    internal bool Save(Func<string> capture)
    {
        if (_store == null || _activeSlot == null)
            return false;

        var slot = _activeSlot.Current;
        if (slot.Key == _unloadedSlot)
        {
            ILog.Warning($"Slot {slot.Value} was not saved, because its save did not load");
            return false;
        }

        try
        {
            if (!_store.Save(slot, capture(), DateTime.UtcNow))
                return false;

            ILog.Print($"Game auto-saved to slot {slot.Value}");
            return true;
        }
        catch (Exception ex)
        {
            ILog.Error($"Failed to save game: {ex.Message}");
            return false;
        }
    }

    /// <summary>A save the player asked for: <see cref="Save" />, and it says when it went through.</summary>
    internal bool SaveManually(Func<string> capture)
    {
        var saved = Save(capture);
        if (saved)
            ILog.Print("Manual save completed");
        return saved;
    }

    /// <summary>
    ///     Reads the active slot and hands its payload to <paramref name="apply" />. The slot is marked as not loaded
    ///     before the file is read, and cleared only when there is no file or <paramref name="apply" /> went through.
    ///     A refused file is logged by the store and left in place; nothing is applied from it.
    /// </summary>
    internal void Load(Action<string> apply)
    {
        if (_store == null || _activeSlot == null)
            return;

        var slot = _activeSlot.Current;
        _unloadedSlot = slot.Key;
        var result = _store.Load(slot);
        if (result.IsMissing)
        {
            _unloadedSlot = null;
            ILog.Print("No save file found - starting fresh");
            return;
        }

        if (!result.IsLoaded)
            return;

        if (!TryApply(apply, result.Envelope!.Payload))
            return;

        _unloadedSlot = null;
        ILog.Print("Game loaded from save file");
    }

    private static bool TryApply(Action<string> apply, string payload)
    {
        try
        {
            apply(payload);
            return true;
        }
        catch (NoSceneToLoadException ex)
        {
            ILog.Error($"Game not loaded: {ex.Message}");
        }
        catch (Exception ex)
        {
            // The exception's own text holds its kind and the code lines it was thrown from (#760).
            ILog.Error($"Failed to load game: {ex}");
        }

        return false;
    }
}
