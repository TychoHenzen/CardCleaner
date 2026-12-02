using System;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services;

/// <summary>The grid map's generator: the shared map phases around <see cref="GridTerrainPhase"/>.</summary>
[Service(typeof(IGridMapGenerator))]
public sealed class GridMapGenerator : IGridMapGenerator
{
    private readonly IMapGenerator _generator;

    public GridMapGenerator(
        ITileCatalog tiles,
        BiomeSet biomes,
        TransitionPairs transitionPairs,
        IWfcMapGeneratorFactory wfcFactory)
    {
        _generator = MapPipeline.GeneratorFor(new GridTerrainPhase(tiles, biomes, transitionPairs, wfcFactory));
    }

    /// <inheritdoc />
    /// <exception cref="MapGenerationCancelledException">Thrown when the token is cancelled.</exception>
    public Task<IGeneratedMap> GenerateAsync(
        MapGenerationConfig config,
        IProgress<float>? progress = null,
        CancellationToken cancellationToken = default) =>
        _generator.GenerateAsync(config, progress, cancellationToken);
}
