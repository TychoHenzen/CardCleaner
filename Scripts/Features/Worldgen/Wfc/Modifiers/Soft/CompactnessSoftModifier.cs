using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers.Soft;

/// <summary>
/// Rounds blobs off: boosts a tile that fills a corner or a gap of its own type and leaves edge growth neutral.
/// A tile without a solid-fill variant (a hedge) gets no boost, so it can still form paths.
/// </summary>
public class CompactnessSoftModifier : IWfcConstraint
{
    private readonly IWfcTileCatalog? _tileCatalog;

    public CompactnessSoftModifier(IWfcTileCatalog? tileCatalog = null)
    {
        _tileCatalog = tileCatalog;
    }

    /// <summary>
    /// Boost multiplier for corner fills (2 same-type neighbors).
    /// Default 1.3 means corner fills are 30% more likely.
    /// </summary>
    public float CornerBoost { get; set; } = 1.3f;

    /// <summary>
    /// Boost multiplier for gap fills (3-4 same-type neighbors).
    /// Default 2.0 means filling in gaps is 100% more likely.
    /// </summary>
    public float GapFillBoost { get; set; } = 2.0f;

    /// <inheritdoc />
    public float GetProbabilityModifier(WfcConstraintContext context)
    {
        // Skip compactness boost for tiles without solid fill (e.g., hedges)
        // These should form linear/path-like shapes, not round blobs
        if (_tileCatalog != null && !HasSolidFillVariant(context.TileId))
            return 1.0f;

        return context.CountSameTypeNeighbors() switch
        {
            0 => 1.0f,           // No match - neutral
            1 => 1.0f,           // Normal edge extension - neutral (don't penalize growth!)
            2 => CornerBoost,    // Corner fill - small boost
            _ => GapFillBoost    // 3-4 neighbors - gap fill - larger boost
        };
    }

    private bool HasSolidFillVariant(string tileId)
    {
        // Unknown tiles count as having solid fill; non-auto-tiles do not
        return _tileCatalog == null || !_tileCatalog.Contains(tileId) || _tileCatalog.HasSolidFillVariant(tileId);
    }
}
