using System;
using System.Threading;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// The irregular map's terrain phase: the mesh terrain from the seed cards over the registered tile and biome
/// registries. It draws nothing from the request's generator, so the placement starts fresh from the seed.
/// </summary>
[Service(typeof(IMeshTerrainPhase))]
public sealed class MeshTerrainPhase : IMeshTerrainPhase
{
    /// <summary>
    /// The ring count of the phase the lazy [Service] scan builds: the map both game scenes play.
    /// </summary>
    public const int DefaultRings = 20;

    private const int RelaxationIterations = 8;

    private readonly ITileCatalog _tiles;
    private readonly BiomeSet _biomes;
    private readonly TransitionPairs _transitionPairs;
    private readonly IWfcTerrainSolver.IFactory _solverFactory;
    private readonly int _rings;

    /// <summary>The scanned constructor: every parameter is a registered service, so the container picks it.</summary>
    public MeshTerrainPhase(
        ITileCatalog tiles,
        BiomeSet biomes,
        TransitionPairs transitionPairs,
        IWfcTerrainSolver.IFactory solverFactory)
        : this(tiles, biomes, transitionPairs, solverFactory, DefaultRings)
    {
    }

    /// <summary>Takes the ring count too: more rings of hexes around the mesh centre make a larger map.</summary>
    internal MeshTerrainPhase(
        ITileCatalog tiles,
        BiomeSet biomes,
        TransitionPairs transitionPairs,
        IWfcTerrainSolver.IFactory solverFactory,
        int rings)
    {
        _transitionPairs = transitionPairs ?? throw new ArgumentNullException(nameof(transitionPairs));
        _tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
        _biomes = biomes ?? throw new ArgumentNullException(nameof(biomes));
        _solverFactory = solverFactory ?? throw new ArgumentNullException(nameof(solverFactory));
        ArgumentOutOfRangeException.ThrowIfLessThan(rings, 1);
        _rings = rings;
    }

    /// <inheritdoc />
    public IMapTerrain Build(MapTerrainRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The terrain generator takes an int seed; the session's ulong seed is cut to its low 32 bits.
        var seed = unchecked((int)request.Config.Seed);

        var terrain = TerrainGeneratorFactory.Create(_tiles, _biomes, _transitionPairs, _solverFactory);
        var sampler = TerrainGeneratorFactory.CardSampler(request.Config.MapSeeds, seed);
        var mesh = terrain.GenerateWithSampler(_rings, sampler, seed, RelaxationIterations);
        request.Progress?.Report(0.9f);

        ILog.Print($"Irregular mesh terrain generated: {_rings} rings, {mesh.Quads.Count} cells");
        return new MeshMapTerrain(mesh);
    }
}
