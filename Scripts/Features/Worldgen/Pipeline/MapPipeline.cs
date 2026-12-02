using System;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>
/// The one home of the phases every map form shares: the seeded generator, the thread hop, cancellation, the
/// placement and the final progress report. A form differs only in its <see cref="IMapTerrainPhase"/>.
/// </summary>
[Service(typeof(IMapPipeline))]
public sealed class MapPipeline : IMapPipeline
{
    /// <param name="grid">The grid map's generator.</param>
    /// <param name="mesh">The irregular map's terrain phase.</param>
    public MapPipeline(IGridMapGenerator grid, IMeshTerrainPhase mesh)
    {
        ArgumentNullException.ThrowIfNull(grid);
        Grid = grid;
        Irregular = GeneratorFor(mesh);
    }

    /// <inheritdoc />
    public IMapGenerator Grid { get; }

    /// <inheritdoc />
    public IMapGenerator Irregular { get; }

    /// <summary>Wraps a terrain phase in the shared phases.</summary>
    internal static IMapGenerator GeneratorFor(IMapTerrainPhase terrain) => new PhasedGenerator(terrain);

    /// <summary>Places the player start and the enemies on a built terrain.</summary>
    internal static IGeneratedMap Populate(IMapTerrain terrain, IRandom rng)
    {
        var placement = MapPopulation.Place(terrain.MapData, rng);
        ILog.Print($"Map populated: start cell {placement.PlayerStartCell}, {placement.EnemyCells.Count} enemies");
        return terrain.Populate(placement);
    }

    private sealed class PhasedGenerator : IMapGenerator
    {
        private readonly IMapTerrainPhase _terrain;

        public PhasedGenerator(IMapTerrainPhase terrain)
        {
            ArgumentNullException.ThrowIfNull(terrain);
            _terrain = terrain;
        }

        /// <exception cref="MapGenerationCancelledException">Thrown when the token is cancelled.</exception>
        public async Task<IGeneratedMap> GenerateAsync(
            MapGenerationConfig config,
            IProgress<float>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(config);

            try
            {
                return await Task.Run(() => Generate(config, progress, cancellationToken), cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                throw new MapGenerationCancelledException("Map generation was cancelled by user", ex);
            }
        }

        private IGeneratedMap Generate(
            MapGenerationConfig config,
            IProgress<float>? progress,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var rng = RandomSources.Create(config.Seed);
            var built = _terrain.Build(new MapTerrainRequest(config, rng, progress), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var map = Populate(built, rng);
            progress?.Report(1f);
            return map;
        }
    }
}
