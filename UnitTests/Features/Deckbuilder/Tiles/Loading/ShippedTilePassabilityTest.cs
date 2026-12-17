using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Tests.Features.Worldgen.Biomes;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Pins which of the tiles the game loads from its Tiled files block movement (#719). A tile drawn raised, with a
/// shadow under it or a cliff edge, blocks, and a tile drawn as a flat patch does not, whatever its name says: Bush2
/// and Mound5 are flat, so they stay walkable. The game's other tile sheets hold only flat ground, so no tile outside
/// the list blocks.
/// </summary>
[TestSuite]
public class ShippedTilePassabilityTest
{
    private static readonly string[] RaisedTileIds =
    {
        "rocks1", "hedge1", "hedge2", "bush1", "bush3", "bush4", "bush5",
        "mound1", "mound2", "mound3", "mound4", "mound7"
    };

    private static readonly string[] RaisedBushAndMoundIds =
    {
        "bush1", "bush3", "bush4", "bush5", "mound1", "mound2", "mound3", "mound4", "mound7"
    };

    private static readonly string[] FlatPatchIds = { "grass1", "grass2", "grass3", "bush2", "mound5" };

    [TestCase]
    public static void TheDarkGreenGrassPatchIsGroundTheMarkerCanWalkOn()
    {
        var tiles = LoadedById();

        AssertThat(tiles.Count).IsGreater(40);
        AssertBool(tiles["grass3"].IsPassable).IsTrue();
    }

    [TestCase]
    public static void RockPilesAndHedgesBlockTheWay()
    {
        var tiles = LoadedById();

        foreach (var id in new[] { "rocks1", "hedge1", "hedge2" })
            AssertBool(tiles[id].IsPassable).OverrideFailureMessage($"{id} should block").IsFalse();
    }

    [TestCase]
    public static void RaisedBushesAndMoundsBlockAndTheFlatPatchesDoNot()
    {
        var tiles = LoadedById();

        foreach (var id in RaisedBushAndMoundIds)
            AssertBool(tiles[id].IsPassable).OverrideFailureMessage($"{id} should block").IsFalse();
        foreach (var id in FlatPatchIds)
            AssertBool(tiles[id].IsPassable).OverrideFailureMessage($"{id} should be walkable").IsTrue();
    }

    [TestCase]
    public static void OnlyTheRaisedTilesAreSolid()
    {
        var solid = ShippedTileData.LoadedTiles()
            .Where(tile => tile.Passability == TilePassability.Solid)
            .Select(tile => tile.Id)
            .Order(System.StringComparer.Ordinal)
            .ToArray();

        AssertThat(solid).IsEqual(RaisedTileIds.Order(System.StringComparer.Ordinal).ToArray());
    }

    private static Dictionary<string, TileDefinition> LoadedById() =>
        ShippedTileData.LoadedTiles().ToDictionary(tile => tile.Id);
}
