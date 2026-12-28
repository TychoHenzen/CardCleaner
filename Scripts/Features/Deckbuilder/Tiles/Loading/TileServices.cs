using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
///     Registers the tile catalog. Its data is read from files on the first resolve, on the main thread: the workshop
///     in the shop resolves the map pipeline and the tile registry in its _Ready. The main menu and the tests that
///     never build a workshop or a map never load it. The [Service] scan builds TileCatalogData and the terrain
///     phases from these entries.
/// </summary>
public static class TileServices
{
    public static void Register(IServiceContainer container, IAssetPaths assetPaths) =>
        container.RegisterLazy<ITileRegistry>(
            () => TileCatalogLoad.Load(assetPaths, container.Resolve<ICompiledAtlasSource>()),
            typeof(ITileMetadataProvider));
}
