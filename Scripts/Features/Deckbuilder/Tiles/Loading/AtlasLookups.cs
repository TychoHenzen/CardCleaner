using System;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// What <see cref="AtlasLoadOrder"/> asks of the outside: the cache of built tiles, the mapping file and the two ways
/// to get the atlas texture. The loader fills them with its engine calls.
/// </summary>
internal sealed class AtlasLookups<TTexture, TTiles>
    where TTexture : class
    where TTiles : class
{
    /// <summary>The tiles built earlier for the mapping path, or null.</summary>
    public required Func<string?, TTiles?> FindCached { get; init; }

    /// <summary>Remembers the tiles built for the mapping path.</summary>
    public required Action<string?, TTiles> Store { get; init; }

    /// <summary>The mapping at the path, or null when it is missing or invalid.</summary>
    public required Func<string?, AtlasMapping.AtlasMappingData?> LoadMapping { get; init; }

    /// <summary>The atlas texture as an engine resource, or null.</summary>
    public required Func<string, TTexture?> LoadResource { get; init; }

    /// <summary>The atlas texture read from its file, or null.</summary>
    public required Func<string, TTexture?> LoadFile { get; init; }
}
