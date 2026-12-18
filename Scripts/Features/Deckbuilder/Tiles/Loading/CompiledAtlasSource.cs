using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// The production <see cref="ICompiledAtlasSource"/>: answers from <see cref="CompiledAtlasLoader"/>. The
/// container finds it by its [Service] attribute, so the composition root never names it.
/// </summary>
[Service(typeof(ICompiledAtlasSource))]
internal sealed class CompiledAtlasSource : ICompiledAtlasSource
{
    public bool IsAvailable(string? mappingPath) => CompiledAtlasLoader.IsCompiledAtlasAvailable(mappingPath);

    public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath)
        => CompiledAtlasLoader.LoadMapping(mappingPath);

    public bool CanBuild(string? mappingPath)
    {
        // The tile set is an engine resource: this class is the one place that touches it for the catalog.
        TileSet? tileSet = CompiledAtlasLoader.LoadCompiledTileSet(mappingPath);
        return tileSet != null;
    }
}
