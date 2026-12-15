using System.Linq;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

namespace CardCleaner.Tests.Mocks;

/// <summary>
/// Pins what the helpers of MockTileRegistry make, so a suite that builds its tiles from the mock gets the tiles
/// the helper names promise, and that its variant queries answer from the variation groups added to it, as the
/// real TileRegistry does.
/// </summary>
[TestSuite]
public class MockTileRegistryTest
{
    [TestCase]
    public static void TestTilesCountDirtAndRockAsTheOnlyGapTiles()
    {
        var registry = MockTileRegistry.CreateWithTestTiles();

        AssertBool(registry.IsGapTile("dirt")).IsTrue();
        AssertBool(registry.IsGapTile("rock")).IsTrue();
        AssertThat(registry.GetGapTiles().Select(tile => tile.Id).ToArray())
            .ContainsExactlyInAnyOrder("dirt", "rock");
    }

    [TestCase]
    public static void TestInstanceVariantsAreTheWeightsOfTheGroupAddedForTheBaseName()
    {
        var registry = RegistryWithFlowerGroup();

        var variants = registry.GetInstanceVariants("flower");

        AssertThat(variants.Select(variant => variant.TileId).ToArray()).ContainsExactly("flower1", "flower2");
        AssertThat(variants.Select(variant => variant.Weight).ToArray()).ContainsExactly(2f, 1f);
    }

    [TestCase]
    public static void TestPerMapVariantIsWhatTheSelectorPicksFromTheGroupAddedForTheBaseName()
    {
        var registry = RegistryWithFlowerGroup();
        var group = registry.GetVariationGroupByBaseName("flower");

        var seeds = Enumerable.Range(0, 20).Select(seed => (ulong)seed).ToArray();
        var picks = seeds.Select(seed => registry.SelectPerMapVariant("flower", RandomSources.Create(seed))).ToArray();
        var expected = seeds
            .Select(seed => WeightedVariantSelector.Select(group, RandomSources.Create(seed)))
            .ToArray();

        AssertThat(picks).ContainsExactly(expected);
        AssertThat(picks.All(tileId => tileId is "flower1" or "flower2")).IsTrue();
        AssertThat(picks.Distinct().Count()).IsEqual(2);
    }

    [TestCase]
    public static void TestVariantQueriesForAnUnknownBaseNameFindNothingAndClearForgetsTheGroups()
    {
        var registry = RegistryWithFlowerGroup();

        AssertThat(registry.SelectPerMapVariant("grass", RandomSources.Create(1UL))).IsNull();
        AssertThat(registry.GetInstanceVariants("grass").Count).IsEqual(0);

        registry.Clear();

        AssertThat(registry.SelectPerMapVariant("flower", RandomSources.Create(1UL))).IsNull();
        AssertThat(registry.GetInstanceVariants("flower").Count).IsEqual(0);
    }

    private static MockTileRegistry RegistryWithFlowerGroup()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(MockTileRegistry.CreateGapTile("flower1"));
        registry.RegisterTile(MockTileRegistry.CreateGapTile("flower2"));
        registry.AddVariationGroup(new VariationGroup("flower", VariationMode.PerGeneration, new[]
        {
            new VariantWeight("flower1", 2f),
            new VariantWeight("flower2", 1f)
        }));
        return registry;
    }
}
