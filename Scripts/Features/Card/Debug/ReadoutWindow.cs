namespace CardCleaner.Scripts.Features.Card.Debug;

/// <summary>
///     The frames counted since the readout last changed: the seconds they took and how many there were. The view
///     holds one, adds each frame to it and reads the average once
///     <see cref="CardEffectComparisonSheet.ReadoutInterval" /> seconds have passed.
/// </summary>
public readonly record struct ReadoutWindow(double Elapsed, int Frames)
{
    /// <summary>The window after one more frame of <paramref name="delta" /> seconds.</summary>
    public ReadoutWindow Add(double delta) => new(Elapsed + delta, Frames + 1);

    /// <summary>Whether enough time has passed to show a new average.</summary>
    public bool IsDue => Elapsed >= CardEffectComparisonSheet.ReadoutInterval;

    /// <summary>The average frame time of the window in milliseconds.</summary>
    public double FrameMs => Frames == 0 ? 0.0 : Elapsed * 1000.0 / Frames;
}
