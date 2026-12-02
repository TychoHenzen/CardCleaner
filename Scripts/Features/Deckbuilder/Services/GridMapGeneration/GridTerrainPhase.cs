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
/// The grid map's terrain phase: variants, card gradient biomes and WFC terrain with a 2x2 window. Once cancelled it
/// stops at the next progress boundary, and a running WFC solve stops within one collapsed cell.
/// </summary>
[Service(typeof(IGridTerrainPhase))]
public sealed class GridTerrainPhase : IGridTerrainPhase
{
    private readonly ITileCatalog _tiles;
    private readonly BiomeSet _biomes;
    private readonly TransitionPairs _transitionPairs;
    private readonly IWfcMapGeneratorFactory _wfcFactory;

    /// <summary>The scanned constructor: every parameter is a registered service.</summary>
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

        // Everything is built per call from the seed. One RNG is drawn in the order GenerateTerrain fixes (variants,
        // the gradient while the biome map is built, terrain) and then by the placement (the start, the enemies),
        // so the same seed and cards always give the same map.
        var config = request.Config;
        var rng = request.Rng;
        var gradient = Gradients.FromCards(config.MapSeeds, rng);
        var biomeProvider = BiomeMaps.Create(
            _biomes,
            gradient.GetSignatureAt,
            config.Size,
            _tiles.GetDefaultPassableTileId(),
            _tiles.GetDefaultSolidTileId());
        var wfcGenerator = _wfcFactory.Create(_transitionPairs.Pairs, _tiles);
        var pipeline = CreatePipeline(
            rng, biomeProvider, _tiles, wfcGenerator, _biomes, gradient);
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
