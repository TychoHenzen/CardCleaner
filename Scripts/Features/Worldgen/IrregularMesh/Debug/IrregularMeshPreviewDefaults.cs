namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// Defaults of the preview's inspector properties, which the reset-to-default button reverts to.
/// </summary>
internal static class IrregularMeshPreviewDefaults
{
    internal const int Rings = 6;
    internal const float HexRadius = 1.0f;
    internal const float MergeProbability = 0.7f;
    internal const int RelaxationIterations = 15;
    internal const int Seed = 12345;
    internal const int NumIslands = 5;
    internal const float VisualScale = 50f;

    /// <summary>The default of a whole-number property, or null when the named property has none.</summary>
    internal static int? IntFor(string property) => property switch
    {
        "Rings" => Rings,
        "RelaxationIterations" => RelaxationIterations,
        "Seed" => Seed,
        "NumIslands" => NumIslands,
        _ => null
    };

    /// <summary>The default of a decimal property, or null when the named property has none.</summary>
    internal static float? FloatFor(string property) => property switch
    {
        "HexRadius" => HexRadius,
        "MergeProbability" => MergeProbability,
        "VisualScale" => VisualScale,
        _ => null
    };
}
