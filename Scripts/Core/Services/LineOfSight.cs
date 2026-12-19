using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>
///     Line of sight by ray: two cells see each other unless an opaque shape lies between them. The physics probe
///     answers where a ray stops; this class decides what that means.
/// </summary>
public sealed class LineOfSight(ISightProbe probe) : IVisibilityChecker
{
    public bool CanSee(int fromCellId, int toCellId, IMapData mapData)
    {
        if (fromCellId == toCellId) return true;

        var from = mapData.GetCellCenter(fromCellId);
        var to = mapData.GetCellCenter(toCellId);
        return CanSee(from, to, mapData);
    }

    public bool CanSee(Vector2 fromPosition, Vector2 toPosition, IMapData mapData)
    {
        if (fromPosition.IsEqualApprox(toPosition)) return true;

        var hit = probe.Cast(fromPosition, toPosition);

        // If no intersection, we can see
        if (hit == null)
            return true;

        // A hit on the destination's own collision shape does not block: an opaque target stays visible,
        // while opaque cells in front of it still block the ray.
        return probe.ShapeContains(hit.Value, toPosition);
    }
}
