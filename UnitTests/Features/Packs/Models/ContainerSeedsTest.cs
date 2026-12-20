using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Packs.Services;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class ContainerSeedsTest
{
    private const ulong SeedA = 777;
    private const ulong SeedB = 778;
    private const ulong SeedSearchLimit = 20000;

    [TestCase]
    public static void BoosterBoxesWithDifferentSeedsGiveTheirBoostersDifferentSeeds()
    {
        var first = Enumerable.Range(0, 8).Select(i => ContainerSeeds.ChildOf(SeedA, i)!.Value).ToList();
        var second = Enumerable.Range(0, 8).Select(i => ContainerSeeds.ChildOf(SeedB, i)!.Value).ToList();

        AssertThat(first.Distinct().Count()).IsEqual(first.Count);
        AssertThat(second.Intersect(first).Any()).IsFalse();
    }

    [TestCase]
    public static void ABoosterBoxWithTheSameSeedGivesTheSameBoosterSeedsAndSoTheSameCards()
    {
        var first = Cards(SeedA);
        var second = Cards(SeedA);

        AssertThat(first.Count).IsEqual(CardContainerLayout.ItemsPerContainer * CardContainerLayout.ItemsPerContainer);
        AssertThat(second.SequenceEqual(first)).IsTrue();
        // The cards themselves are mostly all zero, so two booster boxes are compared by the seeds of their boosters.
        AssertThat(BoosterSeeds(SeedA).SequenceEqual(BoosterSeeds(SeedA))).IsTrue();
        AssertThat(BoosterSeeds(SeedA).SequenceEqual(BoosterSeeds(SeedB))).IsFalse();
    }

    [TestCase]
    public static void BoostersWithTheSameSeedOpenToIdenticalCards()
    {
        // Most boosters are all ordinary (all-zero) cards, which would match for any seed, so the test uses the
        // first seed whose booster holds a special card. The generator is seeded, so the search finds the same seed
        // on every run.
        var seed = FirstSeedWithSpecialBooster();

        var first = Booster(seed);
        var second = Booster(seed);

        AssertThat(first.Any(card => card.HasMagicalPotential())).IsTrue();
        AssertThat(second.Select(Key).ToArray()).IsEqual(first.Select(Key).ToArray());
    }

    [TestCase]
    public static void AContainerWithNoParentSeedGivesItsChildrenNone()
    {
        AssertThat(ContainerSeeds.ChildOf(null, 3)).IsNull();
        AssertThat(ContainerSeeds.ChildOf(SeedA, 3)).IsEqual(ContainerSeeds.ChildSeed(SeedA, 3));
    }

    [TestCase]
    public static void AContainerDrawsFromTheSharedSourceOnlyWhenItIsSaved()
    {
        var shared = RandomSources.Create(SeedA);
        var reference = RandomSources.Create(SeedA);

        // Starting up draws nothing, so opening unseeded boxes keeps the shared source's draw order.
        AssertThat(shared.Randi()).IsEqual(reference.Randi());

        var seed = ContainerSeeds.ForSave(null, shared);

        // Saving draws exactly one seed (two draws), and a container that has one draws nothing more.
        AssertThat(seed.HasValue).IsTrue();
        AssertThat(ContainerSeeds.ForSave(seed, shared)!.Value).IsEqual(seed!.Value);
        reference.Randi();
        reference.Randi();
        AssertThat(shared.Randi()).IsEqual(reference.Randi());
    }

    [TestCase]
    public static void AContainerWithNoSeedAndNoSharedSourceHasNoSeedToSave()
    {
        AssertThat(ContainerSeeds.ForSave(null, null)).IsNull();
        AssertThat(ContainerSeeds.ForSave(9UL, null)!.Value).IsEqual(9UL);
    }

    private static List<ulong> BoosterSeeds(ulong packSeed) =>
        Enumerable.Range(0, CardContainerLayout.ItemsPerContainer)
            .Select(i => ContainerSeeds.ChildOf(packSeed, i)!.Value).ToList();

    [TestCase]
    public static void ATestGeneratorWinsOverTheSourceAndTheSourceIsOnlyAskedWithoutOne()
    {
        var given = new CardPackGenerator(RandomSources.Create(SeedA));
        var asked = 0;

        AssertThat(PackGenerators.For(given, () =>
        {
            asked++;
            return RandomSources.Create(SeedB);
        })).IsSame(given);
        AssertThat(asked).IsEqual(0);

        var drawn = PackGenerators.For(null, () =>
        {
            asked++;
            return RandomSources.Create(SeedA);
        }).OpenBooster().Select(Key).ToArray();
        AssertThat(asked).IsEqual(1);
        AssertThat(drawn).IsEqual(Booster(SeedA).Select(Key).ToArray());
    }

    // The cards of a booster box's eight boosters, each rolled from its own child seed.
    private static List<string> Cards(ulong packSeed) =>
        Enumerable.Range(0, CardContainerLayout.ItemsPerContainer)
            .SelectMany(i => Booster(ContainerSeeds.ChildOf(packSeed, i)!.Value))
            .Select(Key).ToList();

    private static CardCleaner.Scripts.Features.Card.Models.CardSignature[] Booster(ulong seed) =>
        PackGenerators.For(null, () => RandomSources.Create(seed)).OpenBooster();

    private static string Key(CardCleaner.Scripts.Features.Card.Models.CardSignature card) =>
        string.Join(",", card.Elements);

    private static ulong FirstSeedWithSpecialBooster()
    {
        for (ulong seed = 1; seed < SeedSearchLimit; seed++)
        {
            if (Booster(seed).Any(card => card.HasMagicalPotential()))
                return seed;
        }

        throw new System.InvalidOperationException($"No booster seed below {SeedSearchLimit} holds a special card.");
    }
}
