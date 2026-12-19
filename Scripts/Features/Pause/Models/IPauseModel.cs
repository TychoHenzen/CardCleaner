using System;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Scripts.Features.Pause.Models;

/// <summary>
///     What the pause menu decides: when Escape pauses or resumes, which parts of the screen show, what the Save
///     button reports and whether Quit to menu may leave. The controller node copies it onto the engine and the
///     buttons call it.
/// </summary>
public interface IPauseModel
{
    /// <summary>Raised after any change to the state below.</summary>
    event Action? Changed;

    /// <summary>
    ///     Raised by every Pause and Unpause, even when <see cref="Paused" /> keeps its value, with the value the
    ///     engine's pause flag must take. Escape resumes a tree that another writer paused, so this is not a diff.
    /// </summary>
    event Action<bool>? PausedChanged;

    /// <summary>Whether the game is paused by this menu.</summary>
    bool Paused { get; }

    /// <summary>Whether the pause menu panel shows.</summary>
    bool MenuVisible { get; }

    /// <summary>Whether the in-game UI layer shows (it hides while paused).</summary>
    bool HudVisible { get; }

    /// <summary>Whether the options screen inside the menu shows.</summary>
    bool OptionsVisible { get; }

    /// <summary>The save line's text after a Save or Quit press, or null before one.</summary>
    string? SaveStatus { get; }

    /// <summary>Sets the cursor and save services once they resolve. Either may stay null.</summary>
    void Attach(ICursorOwner? cursor, ISaveGameCommand? save);

    /// <summary>
    ///     Escape: resumes while the tree is paused, does nothing while another owner holds the cursor, and pauses
    ///     otherwise.
    /// </summary>
    void EscapePressed(bool treePaused);

    void Pause();

    void Unpause();

    void OpenOptions();

    void CloseOptions();

    /// <summary>The Save button: saves and sets <see cref="SaveStatus" />.</summary>
    void SavePressed();

    /// <summary>Quit to menu: saves first. Returns true, after resuming, only when the save went through.</summary>
    bool QuitToMenuPressed();
}
