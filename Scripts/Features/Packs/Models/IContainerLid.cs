namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     How far the flaps of a cardboard box are open, from 0 (shut) to 1 (open). It moves toward the target that
///     <see cref="SetOpen" /> gives it, a step at a time.
/// </summary>
public interface IContainerLid
{
    /// <summary>True while the flaps are set open.</summary>
    bool IsOpen { get; }

    /// <summary>How far the flaps are open, from 0 to 1.</summary>
    float Progress { get; }

    /// <summary>True while the flaps have not yet reached their target.</summary>
    bool Moving { get; }

    /// <summary>Sets the flaps open or shut; they move at once when <paramref name="instantly" /> (a load).</summary>
    void SetOpen(bool open, bool instantly);

    /// <summary>Moves the flaps toward their target over <paramref name="delta" /> seconds.</summary>
    void Advance(float delta);
}
