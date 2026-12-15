namespace CardCleaner.Scripts.Features.Worldgen.Wfc;

/// <summary>Which biome tile lists steer a multi-biome solve, named by the grid map layer the solve draws.</summary>
public enum BiomeListLayer
{
    /// <summary>No list steers the solve.</summary>
    None,

    /// <summary>Each cell draws only the tiles on its own biome's passable list.</summary>
    Ground,

    /// <summary>Each cell draws no auto-tile that is missing from its own biome's foreground list.</summary>
    Foreground
}
