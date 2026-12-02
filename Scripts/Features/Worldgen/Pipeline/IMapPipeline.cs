using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>The generators of both map forms, built over the same shared phases.</summary>
public interface IMapPipeline
{
    /// <summary>Generates the regular grid map.</summary>
    IMapGenerator Grid { get; }

    /// <summary>Generates the irregular mesh map.</summary>
    IMapGenerator Irregular { get; }
}
