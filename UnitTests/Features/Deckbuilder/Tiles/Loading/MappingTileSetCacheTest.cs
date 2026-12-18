using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// One built tile set for each mapping file, so a tile set built for another mapping (a test's) never replaces the
/// game's. A mapping path of null is the default mapping.
/// </summary>
[TestSuite]
public class MappingTileSetCacheTest
{
    private const string Default = "res://default.json";

    [TestCase]
    public static void ANullPathIsTheDefaultMapping()
    {
        var cache = new MappingTileSetCache<string>(Default);
        cache.Store(null, "game");

        AssertThat(cache.Find(Default)).IsEqual("game");
        AssertThat(cache.KeyOf(null)).IsEqual(Default);
    }

    [TestCase]
    public static void AnotherMappingKeepsItsOwnValueAndLeavesTheGamesAlone()
    {
        var cache = new MappingTileSetCache<string>(Default);
        cache.Store(null, "game");
        cache.Store("user://test.json", "test");

        AssertThat(cache.Find(null)).IsEqual("game");
        AssertThat(cache.Find("user://test.json")).IsEqual("test");
        AssertThat(cache.All.OrderBy(value => value).ToArray()).ContainsExactly("game", "test");
    }

    [TestCase]
    public static void AMappingThatWasNeverBuiltHasNoValueAndClearingForgetsAll()
    {
        var cache = new MappingTileSetCache<string>(Default);
        cache.Store(null, "game");

        AssertThat(cache.Find("user://other.json")).IsNull();
        cache.Clear();
        AssertThat(cache.Find(null)).IsNull();
    }
}
