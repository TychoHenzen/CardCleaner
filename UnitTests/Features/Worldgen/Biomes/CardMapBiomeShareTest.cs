using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.Mocks;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// Which biomes a map takes from the cards that made it, over the biomes the game ships (#727). A card's gradient
/// gives every place a signature near the card's own, so one desert card makes a desert map. The sampler used to
/// return a blank signature in 73 percent of its calls, and a blank signature is closest to plains.
/// </summary>
[TestSuite]
public class CardMapBiomeShareTest
{
    private const ulong Seed = 4242;
    private static readonly Vector2I MapSize = new(57, 57);
    private static readonly CardSignature Desert = new(new[] { 0.3f, 0.7f, 0.3f, 0.4f, 0f, -0.2f, -0.2f, 0.3f });
    private static readonly CardSignature Tundra = new(new[] { 0.2f, -0.7f, 0.5f, 0.3f, 0f, 0.1f, 0f, -0.1f });

    [TestCase]
    public static void AMapFromOneDesertCardIsDesertOnEveryCell()
    {
        var shares = BiomeCells(new[] { Desert }, Seed);

        AssertThat(shares.Keys.ToArray()).IsEqual(new[] { "desert" });
        AssertThat(shares["desert"]).IsEqual(MapSize.X * MapSize.Y);
    }

    [TestCase]
    public static void AMapFromOneDesertCardIsDesertOnEveryCellForEverySeed()
    {
        for (ulong seed = 1; seed <= 10; seed++)
            AssertThat(BiomeCells(new[] { Desert }, seed).Keys.ToArray()).IsEqual(new[] { "desert" });
    }

    [TestCase]
    public static void ADesertCardAndATundraCardShareTheMapBetweenTheirBiomes()
    {
        var shares = BiomeCells(new[] { Desert, Tundra }, Seed);
        var desert = shares.GetValueOrDefault("desert");
        var tundra = shares.GetValueOrDefault("tundra");
        var plains = shares.GetValueOrDefault("plains");

        AssertThat(desert + tundra).IsGreater(MapSize.X * MapSize.Y / 2);
        AssertThat(desert).IsGreater(plains);
        AssertThat(tundra).IsGreater(plains);
    }

    [TestCase]
    public static void TheCabinetPreviewOfOneDesertCardHoldsDesertAloneAtOneHundredPercent()
    {
        var distribution = BiomeDistributionCalculator.Calculate(new[] { Desert }, ShippedBiomes());

        var shown = distribution.Where(share => share.Value > 0.001f).ToList();
        AssertThat(shown.Count).IsEqual(1);
        AssertThat(shown[0].Key).IsEqual("desert");
        AssertThat(shown[0].Value).IsEqual(1f);
    }

    // The biome of every cell of the biome map the grid pipeline builds, as GridTerrainPhase builds it: one RNG
    // seeds the gradient, the gradient fills the biome provider, and the pipeline reads the provider cell by cell.
    // No WFC generator is given, so the pipeline fills the tiles with its random fallback; the biome map is the
    // same either way.
    private static Dictionary<string, int> BiomeCells(CardSignature[] cards, ulong seed)
    {
        var biomes = ShippedBiomes();
        var rng = RandomSources.Create(seed);
        var gradient = Gradients.FromCards(cards, rng);
        var provider = BiomeMaps.Create(biomes, gradient.GetSignatureAt, MapSize);
        var pipeline = GridTerrainPhase.CreatePipeline(rng, provider, new MockTileRegistry().ToCatalogData());

        var map = pipeline.GenerateTerrain(MapSize);

        return map.BiomeMap!.Cast<string>().GroupBy(id => id).ToDictionary(group => group.Key, group => group.Count());
    }

    private static BiomeSet ShippedBiomes()
    {
        var registry = new BiomeRegistry();
        registry.LoadFromData(ShippedTileData.Paths);
        AssertThat(registry.Count).IsEqual(10);
        return registry.ToBiomeSet();
    }
}
