using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using Godot;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>Builds finished grid maps from a bare generation pipeline, as the map pipeline does.</summary>
internal static class GridTestMaps
{
    /// <summary>The pipeline's terrain with the player start and enemies placed from <paramref name="rng" />.</summary>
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
