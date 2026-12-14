using System;
using System.Collections.Generic;
using System.Threading;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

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

/// <summary>
/// The front door the grid map pipeline uses to run WFC. The tuning properties and the single-biome Generate stay
/// on <see cref="WfcMapGenerator"/>.
/// </summary>
public interface IWfcMapGenerator
{
    /// <summary>
    /// How many times a solve is retried with a derived seed before it fails.
    /// </summary>
    int MaxRetries { get; set; }

    /// <summary>
    /// The generator's connectivity rule. On, each solve keeps passable cells from being split by a blocked tile, and
    /// the grid map joins any walkable areas that are still apart once its two layers are merged. Off, neither runs.
    /// </summary>
    bool EnableConnectivity { get; set; }

    /// <summary>
    /// Sets the tile variant picked for each variant group, keyed by group base name.
    /// </summary>
    void SetSelectedVariants(Dictionary<string, string>? selectedVariants);

    /// <summary>
    /// Generates a map whose tiles follow the biome each cell falls in, optionally biased by a strength field.
    /// <paramref name="biomeLists"/> names the list of each cell's own biome that also limits what it draws; a list
    /// that names none of the tiles the solve can draw limits nothing.
    /// </summary>
    WfcGenerationResult GenerateMultiBiome(
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> getBiomeAt,
        Vector2I size,
        ulong seed,
        IBiomeStrengthField? strengths = null,
        Func<string, bool>? tileFilter = null,
        BiomeListLayer biomeLists = BiomeListLayer.None,
        CancellationToken cancellationToken = default);
}
