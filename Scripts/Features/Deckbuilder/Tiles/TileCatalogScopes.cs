using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles;

/// <summary>
/// Narrower views of a tile catalog, for a generator that must not see every tile the game loads.
/// </summary>
public static class TileCatalogScopes
{
    /// <summary>
    /// A snapshot of the catalog without the named tiles. A variation group loses the variants among them, and a group
    /// left with fewer than two variants is dropped, as a catalog builds no group of one. With no tile to leave out,
    /// the catalog itself comes back.
    /// </summary>
    public static ITileCatalog Excluding(this ITileCatalog tiles, IReadOnlySet<string> tileIds)
    {
        if (tileIds.Count == 0)
            return tiles;

        var groups = tiles.GetAllVariationGroups()
            .Select(group => group.Variants.Any(variant => tileIds.Contains(variant.TileId))
                ? new VariationGroup(
                    group.BaseName, group.Mode, group.Variants.Where(variant => !tileIds.Contains(variant.TileId)))
                : group)
            .Where(group => group.Variants.Count >= 2);
        return new TileCatalogData(tiles.GetAllTiles().Where(tile => !tileIds.Contains(tile.Id)), groups);
    }
}
