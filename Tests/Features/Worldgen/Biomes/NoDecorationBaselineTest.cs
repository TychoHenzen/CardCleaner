using System;
using System.Linq;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The grounds whose weight sets the odds that a cell draws no decoration (NoDecorationBaseline, #733) are tiles of the
/// game's catalog with no auto-tile variants. A renamed or removed id leaves the set and the odds of no decoration fall
/// with it, so each id has to name such a tile.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NoDecorationBaselineTest
{
    private static readonly Lazy<TileCatalogData> Catalog =
        new(() => TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())));

    [TestCase(Timeout = 60000)]
    public static void EveryBaselineIdNamesAGroundOfTheGamesCatalog()
    {
        // The 49 grounds of the catalog at #733; a ground added later is no baseline ground.
        AssertThat(NoDecorationBaseline.GroundIds.Count).IsEqual(49);

        var missing = NoDecorationBaseline.GroundIds.Where(id => Catalog.Value.GetTile(id) == null).ToArray();
        var notGrounds = NoDecorationBaseline.GroundIds
            .Where(id => Catalog.Value.GetTile(id)?.HasAutoTileVariants == true).ToArray();

        AssertThat(missing).IsEmpty();
        AssertThat(notGrounds).IsEmpty();
    }
}
