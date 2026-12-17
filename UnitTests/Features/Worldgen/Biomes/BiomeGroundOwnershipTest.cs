using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The snow, water, moss, rock, marsh, dream, cave floor, basalt and cooled lava grounds belong to the tundra, water,
/// forest, mountains, swamp, magical, cave and volcanic biomes (#710 to #714). The tile data restricts each ground to
/// its biome, which keeps the irregular mesh map from drawing it in every biome, and no other biome's list names it.
/// </summary>
[TestSuite]
public class BiomeGroundOwnershipTest
{
    private static readonly string[] OwningBiomes =
        ["tundra", "water", "forest", "mountains", "swamp", "magical", "cave", "volcanic"];

    [TestCase]
    public static void EachOwnedGroundIsAWalkableGroundAllowedInItsOwnBiomeOnly()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var tiles = ShippedTileData.LoadedTiles().ToDictionary(tile => tile.Id);

        foreach (var biomeId in OwningBiomes)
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
    public static void NoOtherBiomeNamesAnOwnedGround()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var ownerOf = OwningBiomes
            .SelectMany(id => biomes[id].PassableTiles.Keys.Select(name => (Name: name, Owner: id)))
            .ToDictionary(ground => ground.Name, ground => ground.Owner);

        var stray = biomes
            .SelectMany(pair => NamesOf(pair.Value)
                .Where(name => ownerOf.TryGetValue(name, out var owner) && owner != pair.Key)
                .Select(name => $"{pair.Key} names {name}, a ground of {ownerOf[name]}"))
            .ToList();

        AssertThat(ownerOf.Count).IsGreater(10);
        AssertString(string.Join('\n', stray)).IsEmpty();
    }

    private static IEnumerable<string> NamesOf(BiomeData biome) =>
        biome.PassableTiles.Keys.Concat(biome.BlockedTiles.Keys).Concat(biome.ForegroundTiles);
}
