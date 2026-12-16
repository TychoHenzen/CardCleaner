using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Biomes;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// Every name on a biome's passable, blocked or foreground tile list in tiles.json is a tile the game loads. The
/// check reads the default Tiled catalog, which the game loads while Data/Tiled/tileset.tmx exists, not the
/// tiles.json fallback. Every ground on a passable list also has
/// a tile in the compiled atlas (#713), which the map draws it from.
/// </summary>
[TestSuite]
public class BiomeTileListsTest
{
    [TestCase]
    public static void EveryNameOnTheShippedBiomeListsIsALoadedTile()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var loaded = ShippedTileData.LoadedTileIds();

        // The check means nothing against an empty catalog or no biomes.
        AssertThat(loaded.Count).IsGreater(40);
        AssertThat(biomes.Count).IsEqual(10);
        AssertString(string.Join('\n', MissingNames(biomes, loaded))).IsEmpty();
    }

    [TestCase]
    public static void ANameThatNoLoadedTileHasFailsNamingTheBiomeAndTheName()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        biomes["plains"].PassableTiles["snow_drift"] = 0.1f;

        var missing = MissingNames(biomes, ShippedTileData.LoadedTileIds());

        AssertThat(missing.Count).IsEqual(1);
        AssertString(missing[0]).Contains("plains").Contains("snow_drift");
    }

    [TestCase]
    public static void ABlockedListNameThatNoLoadedTileHasFailsToo()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        biomes["desert"].BlockedTiles["cactus_patch"] = 0.1f;

        var missing = MissingNames(biomes, ShippedTileData.LoadedTileIds());

        AssertThat(missing.Count).IsEqual(1);
        AssertString(missing[0]).Contains("desert").Contains("cactus_patch");
    }

    [TestCase]
    public static void AForegroundListNameThatNoLoadedTileHasFailsToo()
    {
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        biomes["desert"].ForegroundTiles.Add("cactus_patch");

        var missing = MissingNames(biomes, ShippedTileData.LoadedTileIds());

        AssertThat(missing.Count).IsEqual(1);
        AssertString(missing[0]).Contains("desert").Contains("foregroundTiles").Contains("cactus_patch");
    }

    [TestCase]
    public static void AnOldGroundNameFailsTheCheck()
    {
        // The names the lists held before they named loaded tiles, such as grass and plains_grass_tall.
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        biomes["plains"].PassableTiles["plains_grass_tall"] = 0.25f;

        var missing = MissingNames(biomes, ShippedTileData.LoadedTileIds());

        AssertThat(missing.Count).IsEqual(1);
        AssertString(missing[0]).Contains("plains").Contains("plains_grass_tall");
    }

    [TestCase]
    public static void EveryGroundOnAPassableListHasATileInTheCompiledAtlas()
    {
        // The map draws a ground from the compiled atlas, so a ground the atlas was not compiled with is a blank cell.
        var biomes = BiomeDataLoader.LoadBiomes(ShippedTileData.Paths);
        var atlas = new CompiledTransitionResolver(ShippedTileData.Paths);

        var blank = biomes.OrderBy(pair => pair.Key)
            .SelectMany(pair => pair.Value.PassableTiles.Keys, (pair, name) => (Biome: pair.Key, Name: name))
            .Where(ground => atlas.ResolveSolidFill(ground.Name) == null)
            .Select(ground => $"Biome '{ground.Biome}' draws '{ground.Name}' as ground, "
                + "but the compiled atlas holds no tile for it.")
            .ToList();

        AssertThat(biomes.Count).IsEqual(10);
        AssertString(string.Join('\n', blank)).IsEmpty();
    }

    [TestCase]
    public static void AGroundTheAtlasWasNotCompiledWithHasNoTile()
    {
        var atlas = new CompiledTransitionResolver(ShippedTileData.Paths);

        AssertThat(atlas.ResolveSolidFill("marsh_moss_a")).IsNotNull();
        AssertThat(atlas.ResolveSolidFill("snow_drift")).IsNull();
    }

    /// <summary>One message for each list name that no loaded tile has: the biome, the list and the name.</summary>
    private static List<string> MissingNames(
        IReadOnlyDictionary<string, BiomeData> biomes, IReadOnlySet<string> loaded) =>
        biomes.OrderBy(pair => pair.Key)
            .SelectMany(pair => ListsOf(pair.Value), (pair, list) => (Biome: pair.Key, list.Name, list.Names))
            .SelectMany(list => list.Names.Where(name => !loaded.Contains(name)), (list, name) =>
                $"Biome '{list.Biome}' {list.Name} names '{name}', which the loaded tile catalog does not hold.")
            .ToList();

    private static (string Name, IEnumerable<string> Names)[] ListsOf(BiomeData biome) =>
    [
        ("passableTiles", biome.PassableTiles.Keys),
        ("blockedTiles", biome.BlockedTiles.Keys),
        ("foregroundTiles", biome.ForegroundTiles)
    ];
}
