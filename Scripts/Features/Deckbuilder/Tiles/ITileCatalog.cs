using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Wfc;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles;

/// <summary>
/// The tile queries the map generators need, without the concrete snapshot that answers them. Generators and
/// their helpers take this interface; <see cref="TileCatalogData"/> is built only by the composition root.
/// </summary>
public interface ITileCatalog : IWfcTileCatalog
{
    string? GetDefaultPassableTileId();

    string? GetDefaultSolidTileId();

    TileDefinition? GetTile(string id);

    IReadOnlyList<TileDefinition> GetAllTiles();

    IEnumerable<VariationGroup> GetAllVariationGroups();

    string? SelectPerMapVariant(string baseName, IRandom rng);

    /// <summary>
    /// A snapshot of the catalog without the named tiles, for a generator that must not see every tile the game loads.
    /// A variation group loses the variants among them, and a group left with fewer than two variants is dropped, as a
    /// catalog builds no group of one. With no tile to leave out, the catalog itself comes back.
    /// </summary>
    ITileCatalog Excluding(IReadOnlySet<string> tileIds);
}
