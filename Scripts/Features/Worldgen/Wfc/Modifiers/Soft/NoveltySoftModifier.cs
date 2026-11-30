using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers.Soft;

/// <summary>Boosts tiles that would start a new blob without same-type neighbors.</summary>
public class NoveltySoftModifier : IWfcConstraint
{
    /// <summary>Sets the weight multiplier for isolated tile placements.</summary>
    public float NoveltyBoost { get; set; } = 3.0f;

    /// <summary>
    /// Creates a novelty modifier with default settings.
    /// </summary>
    public NoveltySoftModifier()
    {
    }

    /// <inheritdoc />
    public float GetProbabilityModifier(WfcConstraintContext context)
    {
        // Only boost tiles that would start a new isolated blob
        return context.CountSameTypeNeighbors() == 0 ? NoveltyBoost : 1.0f;
    }
}
