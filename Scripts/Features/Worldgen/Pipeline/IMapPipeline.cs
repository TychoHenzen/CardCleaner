using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>Hands out the generator of each map form. Both run the same phases around their own terrain.</summary>
public interface IMapPipeline
{
    /// <summary>The grid map's generator.</summary>
    IMapGenerator Grid { get; }

    /// <summary>The irregular map's generator.</summary>
    IMapGenerator Irregular { get; }
}
