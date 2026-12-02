using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>A built terrain that still waits for its player start and enemies.</summary>
public interface IMapTerrain
{
    /// <summary>The cells the placement is chosen from.</summary>
    IMapData MapData { get; }

    /// <summary>Writes the placement into the terrain and returns the finished map.</summary>
    IGeneratedMap Populate(MapPlacement placement);
}
