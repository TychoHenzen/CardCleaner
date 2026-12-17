using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Selectors;

/// <summary>
/// Holds the combined weight of one group of tiles in a cell at what the group's baseline tiles weigh there. A tile
/// of the group that is not a baseline tile takes its share of that weight instead of adding to it, so the odds that
/// the cell draws something from the group stay the same however many tiles the catalog gains.
/// </summary>
/// <remarks>
/// The grid map's top layer groups the tiles with no auto-tile variants, the grounds: each is one choice to draw no
/// decoration, so the odds of no decoration used to rise with every ground. The baseline is the grounds of the
/// catalog the owner chose the amount of decoration for. A cell whose group holds only baseline tiles, or none of them,
/// is left as it is.
/// </remarks>
internal sealed class WfcTileBudget
{
    private readonly IReadOnlySet<string> _members;
    private readonly IReadOnlySet<string> _baseline;

    /// <param name="members">The tiles of the group.</param>
    /// <param name="baseline">The tiles whose combined weight the group keeps. Tiles outside it are ignored.</param>
    public WfcTileBudget(IReadOnlySet<string> members, IReadOnlySet<string> baseline)
    {
        _members = members;
        _baseline = baseline;
    }

    /// <summary>Scales the weights of the group's tiles in a cell, in place. Other tiles keep their weight.</summary>
    internal void Apply(List<(string tileId, float weight)> candidates)
    {
        var all = 0f;
        var baseline = 0f;
        foreach (var (tileId, weight) in candidates)
            Add(tileId, weight, ref all, ref baseline);

        var scale = ScaleOf(all, baseline);
        if (scale == 1f)
            return;

        for (var i = 0; i < candidates.Count; i++)
        {
            var (tileId, weight) = candidates[i];
            if (_members.Contains(tileId))
                candidates[i] = (tileId, weight * scale);
        }
    }

    /// <summary>Scales the weights of the group's tiles in a cell, in place. Other tiles keep their weight.</summary>
    internal void Apply(Dictionary<string, float> weights)
    {
        var all = 0f;
        var baseline = 0f;
        foreach (var (tileId, weight) in weights)
            Add(tileId, weight, ref all, ref baseline);

        var scale = ScaleOf(all, baseline);
        if (scale == 1f)
            return;

        foreach (var tileId in new List<string>(weights.Keys))
        {
            if (_members.Contains(tileId))
                weights[tileId] *= scale;
        }
    }

    private void Add(string tileId, float weight, ref float all, ref float baseline)
    {
        if (!_members.Contains(tileId))
            return;

        all += weight;
        if (_baseline.Contains(tileId))
            baseline += weight;
    }

    // A group with no weight, or with no baseline tile weighing anything, has nothing to hold the total to.
    private static float ScaleOf(float all, float baseline) => all <= 0f || baseline <= 0f ? 1f : baseline / all;
}
