using System.Threading;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>The one phase that differs between map forms: it builds the terrain the pipeline then populates.</summary>
public interface IMapTerrainPhase
{
    /// <summary>Builds the terrain off the main thread, reporting progress below 1.</summary>
    IMapTerrain Build(MapTerrainRequest request, CancellationToken cancellationToken);
}
