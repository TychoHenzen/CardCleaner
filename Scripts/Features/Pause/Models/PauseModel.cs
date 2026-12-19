using System;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Scripts.Features.Pause.Models;

internal sealed class PauseModel : IPauseModel
{
    private ICursorOwner? _cursor;
    private ISaveGameCommand? _save;

    public event Action? Changed;

    public event Action<bool>? PausedChanged;

    public bool Paused { get; private set; }

    public bool MenuVisible { get; private set; }

    public bool HudVisible { get; private set; } = true;

    public bool OptionsVisible { get; private set; }

    public string? SaveStatus { get; private set; }

    public void Attach(ICursorOwner? cursor, ISaveGameCommand? save)
    {
        _cursor = cursor;
        _save = save;
    }

    public void EscapePressed(bool treePaused)
    {
        if (treePaused)
        {
            Unpause();
            return;
        }

        // While something else holds the cursor (a PC screen), Escape belongs to that screen, not to pause
        if (_cursor != null && _cursor.HasClaimOtherThan(this))
            return;

        Pause();
    }

    public void Pause()
    {
        Paused = true;
        MenuVisible = true;
        HudVisible = false;

        // The pause menu holds a cursor claim while it is open
        _cursor?.Claim(this);
        PausedChanged?.Invoke(true);
        Changed?.Invoke();
    }

    public void Unpause()
    {
        Paused = false;
        MenuVisible = false;
        OptionsVisible = false;
        HudVisible = true;

        _cursor?.Release(this);
        PausedChanged?.Invoke(false);
        Changed?.Invoke();
    }

    public void OpenOptions()
    {
        OptionsVisible = true;
        Changed?.Invoke();
    }

    public void CloseOptions()
    {
        OptionsVisible = false;
        Changed?.Invoke();
    }

    public void SavePressed()
    {
        // No save command (for example, no save service in this scene) reports as a failed save
        var saved = _save?.ManualSave() ?? false;
        SaveStatus = saved ? "Saved" : "Save failed";
        Changed?.Invoke();
    }

    public bool QuitToMenuPressed()
    {
        // Leave only after the save went through: a failed save keeps the player here, paused, with the message shown
        var saved = _save?.ManualSave() ?? false;
        SaveStatus = saved ? "Saved" : "Save failed - not leaving";
        Changed?.Invoke();
        if (!saved)
            return false;

        Unpause();
        return true;
    }
}
