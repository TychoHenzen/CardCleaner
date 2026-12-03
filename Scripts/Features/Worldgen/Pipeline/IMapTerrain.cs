using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>A built terrain that has no player start or enemies yet.</summary>
public interface IMapTerrain
{
    /// <summary>The map data the placement is picked from.</summary>
    IMapData MapData { get; }

    /// <summary>Puts the placement on the terrain and returns the finished map.</summary>
    IGeneratedMap Populate(MapPlacement placement);
}
