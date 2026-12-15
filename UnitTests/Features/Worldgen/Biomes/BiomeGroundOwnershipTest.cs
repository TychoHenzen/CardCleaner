using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The snow and water grounds belong to the tundra and water biomes (#712). The tile data restricts each ground to its
/// biome, which keeps the irregular mesh map from drawing it in every biome, and no other biome's list names it.
/// </summary>
[TestSuite]
public class BiomeGroundOwnershipTest
{
    [TestCase]
    public static void EachTundraAndWaterGroundIsAWalkableGroundAllowedInItsOwnBiomeOnly()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var tiles = ShippedTileData.LoadedTiles().ToDictionary(tile => tile.Id);

        foreach (var biomeId in new[] { "tundra", "water" })
        {
            var grounds = biomes[biomeId].PassableTiles.Keys.ToList();
            AssertThat(grounds.Count).IsGreater(1);
            foreach (var id in grounds)
            {
                AssertThat(tiles.ContainsKey(id)).OverrideFailureMessage($"{biomeId} names unloaded {id}").IsTrue();
                var tile = tiles[id];
                AssertThat(tile.IsPassable).IsTrue();
                AssertThat(tile.HasAutoTileVariants).IsFalse();
                AssertThat(tile.AllowedBiomes!.ToArray()).IsEqual(new[] { biomeId });
            }
        }
    }

    [TestCase]
    public static void NoOtherBiomeNamesATundraOrWaterGround()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var owned = new[] { "tundra", "water" }.SelectMany(id => biomes[id].PassableTiles.Keys).ToHashSet();

        var stray = biomes.Where(pair => pair.Key != "tundra" && pair.Key != "water")
            .SelectMany(pair => NamesOf(pair.Value).Where(owned.Contains).Select(name => $"{pair.Key} names {name}"))
            .ToList();

        AssertThat(owned.Count).IsGreater(4);
        AssertString(string.Join('\n', stray)).IsEmpty();
    }

    private static IEnumerable<string> NamesOf(BiomeData biome) =>
        biome.PassableTiles.Keys.Concat(biome.BlockedTiles.Keys).Concat(biome.ForegroundTiles);
}
