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
    ///     How much nearer the camera than the top item's origin the origin of each of <paramref name="slabs" />
    ///     (the bottom of the stack first) lies, with <paramref name="gap" /> clear between each item's face and the
    ///     back of the item on top of it. The top item lies at 0 and every item under it further back, so the top
    ///     keeps its place in view however many items the stack holds.
    /// </summary>
    public static float[] Of(IReadOnlyList<HeldSlab> slabs, float gap)
    {
        var depths = new float[slabs.Count];
        for (var i = slabs.Count - 2; i >= 0; i--)
            depths[i] = depths[i + 1] - slabs[i + 1].Behind - gap - slabs[i].Ahead;
        return depths;
    }
}
