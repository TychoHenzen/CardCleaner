using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using Godot;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>Builds a whole grid map from a test's own pipeline: its terrain, then the shared placement.</summary>
internal static class GridTestMaps
{
    /// <summary>Pass the random source the pipeline was built over, so the placement draws after the terrain.</summary>
    internal static SimpleMapData GeneratePopulated(
        this GridMapGenerationPipeline pipeline,
        Vector2I size,
        IRandom rng)
    {
        var map = pipeline.GenerateTerrain(size);
        MapPipeline.Populate(new GridMapTerrain(map), rng);
        return map;
    }
}
