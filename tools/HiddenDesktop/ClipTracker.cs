using System;
using System.Collections.Generic;
using System.Linq;

namespace HiddenDesktop;

/// <summary>
///     Tells a cursor clip the hidden game set from one another program set. The clip is system-wide, so the launcher
///     sees every change to it, but only the game's own must be reported and released: another program that takes its
///     clip, changes it or lets it go is not a breach, and its clip is left alone.
///     <para>
///         A clip is the game's when it is exactly the client rectangle of one of the game's windows, in screen
///         coordinates, because that is the rectangle the game's engine confines the mouse to. Any other change is
///         remembered as the new clip and nothing more.
///     </para>
///     (Kept free of the Win32 calls so the unit tests can compile this file on its own.)
/// </summary>
/// <typeparam name="TRect">A rectangle that compares by value.</typeparam>
/// <param name="current">The clip in force when the launcher started watching.</param>
internal sealed class ClipTracker<TRect>(TRect current)
    where TRect : struct, IEquatable<TRect>
{
    private TRect _last = current;

    /// <summary>
    ///     Looks at the clip in force now. Returns it when it changed since the last look and is a client rectangle in
    ///     <paramref name="gameWindows" />, which is read only when the clip did change. Returns null when it did not
    ///     change, or when something other than the game changed it.
    /// </summary>
    public TRect? Observe(TRect clip, Func<IReadOnlyCollection<TRect>> gameWindows)
    {
        if (clip.Equals(_last))
            return null;

        _last = clip;
        return gameWindows().Contains(clip) ? clip : null;
    }

    /// <summary>Records the clip in force after the launcher released the game's, so it is not seen as a change.</summary>
    public void Released(TRect clipNow) => _last = clipNow;
}
