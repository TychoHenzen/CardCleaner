using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>Picks the rack level a carried container goes back to.</summary>
public static class PutBackRule
{
    /// <summary>
    ///     The index in <paramref name="fitting" /> of the level to use: the level the container came from when it is
    ///     one of them (<paramref name="originIndex" />, or -1 when it came off the floor), else the nearest to
    ///     <paramref name="from" />, the earlier one on a tie. -1 when none fits. The list holds the positions of the
    ///     rack levels that take the container.
    /// </summary>
    public static int Choose(IReadOnlyList<Vector3> fitting, int originIndex, Vector3 from)
    {
        if (originIndex >= 0)
            return originIndex;

        var best = -1;
        var bestDistance = float.MaxValue;
        for (var i = 0; i < fitting.Count; i++)
        {
            var distance = fitting[i].DistanceTo(from);
            if (best < 0 || distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }
}
