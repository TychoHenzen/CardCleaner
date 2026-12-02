using System;
using System.Threading;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// The grid map's terrain phase: variants, biomes from a gradient over the seed cards, then WFC terrain with hard
/// constraints (2x2 window, adjacency rules). A running WFC solve stops within one collapsed cell of cancellation.
/// </summary>
[Service(typeof(IGridTerrainPhase))]
public sealed class GridTerrainPhase : IGridTerrainPhase
{
    private readonly ITileCatalog _tiles;
    private readonly BiomeSet _biomes;
    private readonly TransitionPairs _transitionPairs;
    private readonly IWfcMapGeneratorFactory _wfcFactory;

    public GridTerrainPhase(
        ITileCatalog tiles,
        BiomeSet biomes,
        TransitionPairs transitionPairs,
        IWfcMapGeneratorFactory wfcFactory)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(biomes);
        ArgumentNullException.ThrowIfNull(transitionPairs);
        ArgumentNullException.ThrowIfNull(wfcFactory);
        _tiles = tiles;
        _biomes = biomes;
        _transitionPairs = transitionPairs;
        _wfcFactory = wfcFactory;
    }

    /// <inheritdoc />
    public IMapTerrain Build(MapTerrainRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var config = request.Config;

        // Everything is built per call. The request's generator is drawn in the order
        // GridMapGenerationPipeline.GenerateTerrain fixes (variants, the gradient while the biome map is built,
        // terrain), and the placement draws after that, so the same seed and cards always give the same map.
        var gradient = Gradients.FromCards(config.MapSeeds, request.Rng);
        var biomeProvider = BiomeMaps.Create(
            _biomes,
            gradient.GetSignatureAt,
            config.Size,
            _tiles.GetDefaultPassableTileId(),
            _tiles.GetDefaultSolidTileId());
        var wfcGenerator = _wfcFactory.Create(_transitionPairs.Pairs, _tiles);
        var pipeline = CreatePipeline(
            request.Rng, biomeProvider, _tiles, wfcGenerator, _biomes, gradient);
        pipeline.SetProfiler(new CancellableProgressProfiler(
            request.Progress, GridMapGenerationPipeline.ProgressWeights, cancellationToken));

        var map = pipeline.GenerateTerrain(config.Size, cancellationToken);

        biomeProvider.LogBiomeStats();
        return new GridMapTerrain(map);
    }

    /// <summary>
    /// Builds the generation pipeline over one RNG. Tests use it to run the pipeline with their own biome provider,
    /// WFC generator or gradient.
    /// </summary>
    internal static GridMapGenerationPipeline CreatePipeline(
        IRandom rng,
        IBiomeProvider biomeProvider,
        ITileCatalog tiles,
        IWfcMapGenerator? wfcGenerator = null,
        BiomeSet? biomes = null,
        BaselineGradient? gradient = null)
    {
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(biomeProvider);
        ArgumentNullException.ThrowIfNull(tiles);

        Func<Vector2I, Vector2I, CardSignature>? signatureAt = null;
        if (gradient != null)
            signatureAt = gradient.GetSignatureAt;

        return new GridMapGenerationPipeline(new GridMapGenerationContext
        {
            Rng = rng,
            BiomeProvider = biomeProvider,
            Tiles = tiles,
            WfcGenerator = wfcGenerator,
            Biomes = biomes,
            SignatureAt = signatureAt,
            DefaultPassableTileId = tiles.GetDefaultPassableTileId() ?? "floor",
            DefaultSolidTileId = tiles.GetDefaultSolidTileId() ?? "wall"
        });
    }
}
