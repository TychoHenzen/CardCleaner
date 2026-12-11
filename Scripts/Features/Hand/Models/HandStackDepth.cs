using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     How deep each item of the hand's stack lies in the fan: each one in front of the item under it by that item's
///     reach ahead, a clear gap and its own reach behind, so no item cuts into or touches the one under it and every
///     item is drawn over the items under it.
/// </summary>
public static class HandStackDepth
{
    /// <summary>
    ///     How much nearer the camera than the bottom item's origin the origin of each of <paramref name="slabs" />
    ///     (the bottom of the stack first) lies, with <paramref name="gap" /> clear between each item's face and the
    ///     back of the item on top of it. The bottom item lies at 0.
    /// </summary>
    public static float[] Of(IReadOnlyList<HeldSlab> slabs, float gap)
    {
        var depths = new float[slabs.Count];
        for (var i = 1; i < slabs.Count; i++)
            depths[i] = depths[i - 1] + slabs[i - 1].Ahead + gap + slabs[i].Behind;
        return depths;
    }
}
