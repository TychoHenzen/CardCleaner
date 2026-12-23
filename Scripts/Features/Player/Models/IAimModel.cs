using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     The thing under the crosshair: which one it is, what a click on it would do now, and what a click does. The
///     target is judged again on every scan, so one that goes out of range or stops accepting interaction is dropped at
///     once: the prompt under the crosshair never offers a click that would do nothing.
/// </summary>
public interface IAimModel<T>
    where T : class
{
    /// <summary>
    ///     What a click would use now, or null. A target freed since the last scan reads as null at once, because
    ///     the HUD reads it every frame.
    /// </summary>
    T? Target { get; }

    /// <summary>Where the last scan's ray met something, in world space.</summary>
    Vector3 AimPoint { get; }

    /// <summary>What a click on the target does now, or empty while there is no target.</summary>
    string Prompt { get; }

    /// <summary>The click that does what <see cref="Prompt" /> says: LMB, or Shift+LMB when only that does.</summary>
    string PromptKey { get; }

    /// <summary>Adds a physics step and says whether the next scan is due. Clicks reach the last scan.</summary>
    bool ScanDue(float delta);

    /// <summary>
    ///     Judges what the ray met. <paramref name="hit" /> is the interactable found there, or null;
    ///     <paramref name="point" /> is where the ray met anything, or null when it met nothing.
    /// </summary>
    void Scan(T? hit, Vector3? point);

    /// <summary>
    ///     A left click. Shift reaches the router's plan only here; the prompt and its key name the plain click, or
    ///     the Shift-click when the plain one moves nothing.
    /// </summary>
    void Click(bool pressed, bool shift);
}
