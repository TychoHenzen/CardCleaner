using System.Threading;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>The step that differs between map forms: it builds the terrain the shared phases then populate.</summary>
public interface IMapTerrainPhase
{
    /// <summary>Builds the terrain. The pipeline calls it off the calling thread.</summary>
    IMapTerrain Build(MapTerrainRequest request, CancellationToken cancellationToken);
}
