using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>What the look planner decides for a card, with a catalog of counts and weights, no textures.</summary>
[TestSuite]
public class CardLookPlannerTest
{
    private sealed class Catalog : ICardLookCatalog
    {
        public int[]? RarityCounts { get; init; } = [3, 1, 0, 2, 4, 1, 2];
        public float?[] Weights { get; init; } = [];
        public int[] BaseCounts { get; init; } = [2, 3, 1, 1];
        public int BaseTypeCount => Weights.Length;
        public IRandom RandomFor(ulong seed) => RandomSources.Create(seed);
        public int[]? RarityOptionCounts(CardRarity rarity) => RarityCounts;
        public int[] BaseOptionCounts(int index) => BaseCounts;
        public float? BaseTypeMatchWeight(int index, CardSignature signature) => Weights[index];
    }

    private static CardSignature Special => new CardSignature().With(Element.Febris, 0.6f);

    // Three base types that no zero signature matches, so a mundane card picks among them by its look seed alone.
    private static Catalog Unmatched => new() { Weights = [null, null, null] };

    [TestCase]
    public static void AZeroSignatureCardIsACommonMundaneCardWithWornArt()
    {
        var plan = CardLookPlanner.Plan(new CardSignature(), 11, Unmatched);

        Assertions.AssertThat(plan.Rarity).IsEqual(CardRarity.Common);
        Assertions.AssertString(plan.RarityName).IsEqual("Common");
        Assertions.AssertBool(plan.Magical).IsFalse();
        Assertions.AssertThat(plan.ArtEffects.Rarity).IsEqual(RarityEffect.None);
        Assertions.AssertThat(plan.ArtEffects.Condition).IsEqual(ConditionEffect.Worn);
        Assertions.AssertBool(plan.ArtEffects.NeedsBevelMap).IsFalse();
    }

    [TestCase]
    public static void TheLookSeedDrivesTheEffectSeedOfAMundaneCard()
    {
        var eleven = CardLookPlanner.Plan(new CardSignature(), 11, Unmatched);
        var twelve = CardLookPlanner.Plan(new CardSignature(), 12, Unmatched);

        Assertions.AssertFloat(eleven.ArtEffects.Seed).IsEqual(CardEffectSeed.ForLook(11));
        Assertions.AssertFloat(twelve.ArtEffects.Seed).IsNotEqual(eleven.ArtEffects.Seed);
    }

    [TestCase]
    public static void ANullLookSeedKeepsTheSignatureSeededLook()
    {
        var zero = new CardSignature();

        var first = CardLookPlanner.Plan(zero, null, Unmatched);
        var second = CardLookPlanner.Plan(zero, null, Unmatched);

        Assertions.AssertFloat(first.ArtEffects.Seed).IsEqual(CardEffectSeed.For(zero));
        Assertions.AssertThat(second.RarityPicks).IsEqual(first.RarityPicks);
        Assertions.AssertThat(second.BaseType).IsEqual(first.BaseType);
    }

    [TestCase]
    public static void TheLookSeedIsIgnoredForACardWithMagicalPotential()
    {
        var catalog = new Catalog { Weights = [1f, 0.5f, null] };

        var five = CardLookPlanner.Plan(Special, 5, catalog);
        var nine = CardLookPlanner.Plan(Special, 9, catalog);

        Assertions.AssertBool(five.Magical).IsTrue();
        Assertions.AssertThat(nine.RarityPicks).IsEqual(five.RarityPicks);
        Assertions.AssertThat(nine.BaseType).IsEqual(five.BaseType);
        Assertions.AssertThat(nine.BasePicks).IsEqual(five.BasePicks);
        Assertions.AssertFloat(five.ArtEffects.Seed).IsEqual(CardEffectSeed.For(Special));
        Assertions.AssertFloat(nine.ArtEffects.Seed).IsEqual(CardEffectSeed.For(Special));
    }

    [TestCase]
    public static void ASameLookSeedGivesTheSameLookAndSeedsCoverEveryBaseType()
    {
        var reached = new HashSet<int>();
        var rarityPicks = new HashSet<string>();
        for (var seed = 1; seed <= 64; seed++)
        {
            var plan = CardLookPlanner.Plan(new CardSignature(), seed, Unmatched);
            var again = CardLookPlanner.Plan(new CardSignature(), seed, Unmatched);
            Assertions.AssertThat(again.BaseType).IsEqual(plan.BaseType);
            Assertions.AssertThat(again.BasePicks).IsEqual(plan.BasePicks);
            reached.Add(plan.BaseType);
            rarityPicks.Add(string.Join(",", plan.RarityPicks!));
        }

        // The zero signature matches no base type, so every one is the seed's pick among all three.
        Assertions.AssertThat(reached.Count).IsEqual(3);
        Assertions.AssertThat(rarityPicks.Count).IsGreater(1);
    }

    [TestCase]
    public static void ALayerPicksAnOptionOfItsOwnCountOrNoneWithoutOptions()
    {
        for (var seed = 1; seed <= 50; seed++)
        {
            var plan = CardLookPlanner.Plan(new CardSignature(), seed, Unmatched);

            var picks = plan.RarityPicks!;
            Assertions.AssertThat(picks.Length).IsEqual(7);
            Assertions.AssertThat(picks[1]).IsEqual(0); // one option
            Assertions.AssertThat(picks[2]).IsNull(); // no option
            for (var layer = 0; layer < picks.Length; layer++)
                if (picks[layer] is { } pick)
                    Assertions.AssertThat(pick).IsBetween(0, Unmatched.RarityCounts![layer] - 1);
        }
    }

    [TestCase]
    public static void TheDrawsFollowTheLayerOrderThenTheBaseType()
    {
        var plan = CardLookPlanner.Plan(new CardSignature(), 7, Unmatched);

        var rng = RandomSources.Create(7UL);
        var expectedRarity = Unmatched.RarityCounts!.Select(count => SignatureCardHelper.PickOption(rng, count)).ToArray();
        var expectedBase = SignatureCardHelper.PickUniform(rng, new[] { 0, 1, 2 });
        var expectedPicks = Unmatched.BaseCounts.Select(count => SignatureCardHelper.PickOption(rng, count)).ToArray();

        Assertions.AssertThat(plan.RarityPicks).IsEqual(expectedRarity);
        Assertions.AssertThat(plan.BaseType).IsEqual(expectedBase);
        Assertions.AssertThat(plan.BasePicks).IsEqual(expectedPicks);
    }

    [TestCase]
    public static void ARarityWithoutAVisualPicksNoRarityLayers()
    {
        var plan = CardLookPlanner.Plan(new CardSignature(), 7, new Catalog { RarityCounts = null, Weights = [null] });

        Assertions.AssertThat(plan.RarityPicks).IsNull();
        Assertions.AssertThat(plan.BaseType).IsEqual(0);
    }

    [TestCase]
    public static void ACardWithNoBaseTypesPicksNone()
    {
        foreach (var lookSeed in new int?[] { null, 3 })
        {
            var plan = CardLookPlanner.Plan(new CardSignature(), lookSeed, new Catalog());

            Assertions.AssertThat(plan.BaseType).IsEqual(-1);
            Assertions.AssertThat(plan.BasePicks).IsNull();
        }
    }

    [TestCase]
    public static void ACardWithMagicalPotentialPicksOnlyAMatchingBaseType()
    {
        var catalog = new Catalog { Weights = [null, 0.5f, 2f, null] };
        var reached = new HashSet<int>();
        for (var i = 0; i < 40; i++)
        {
            var signature = new CardSignature().With(Element.Febris, 0.3f + i * 0.01f);
            reached.Add(CardLookPlanner.Plan(signature, null, catalog).BaseType);
        }

        Assertions.AssertBool(reached.IsSubsetOf([1, 2])).IsTrue();
        Assertions.AssertThat(reached.Count).IsGreater(0);
    }

    [TestCase]
    public static void ACardMatchingNoBaseTypeGetsNone()
    {
        var plan = CardLookPlanner.Plan(Special, null, new Catalog { Weights = [null, null] });

        Assertions.AssertThat(plan.BaseType).IsEqual(-1);
        Assertions.AssertThat(plan.BasePicks).IsNull();
    }

    [TestCase]
    public static void EveryElementGetsAGemWithItsSignAndStrength()
    {
        var signature = new CardSignature(new[] { 0.7f, -0.5f, 0f, 0f, 0f, 0f, 0f, 0f });

        var gems = CardLookPlanner.Plan(signature, null, Unmatched).Gems;

        Assertions.AssertThat(gems.Length).IsEqual(8);
        Assertions.AssertBool(gems[0].Positive).IsTrue();
        Assertions.AssertFloat(gems[0].Intensity).IsEqual(0.7f);
        Assertions.AssertBool(gems[1].Positive).IsFalse();
        Assertions.AssertFloat(gems[1].Intensity).IsEqual(0.5f);
        Assertions.AssertFloat(gems[2].Intensity).IsEqual(0f);
    }

    [TestCase]
    public static void AGemGlowsInProportionToItsIntensityAndTheGlowOfItsSign()
    {
        Assertions.AssertFloat(CardLookPlanner.GemStrength(new GemLook(true, 0.5f), 1f, 0.8f)).IsEqual(0.5f);
        Assertions.AssertFloat(CardLookPlanner.GemStrength(new GemLook(false, 0.5f), 1f, 0.8f)).IsEqual(0.4f);
        Assertions.AssertFloat(CardLookPlanner.GemStrength(new GemLook(false, 0f), 1f, 0.8f)).IsEqual(0f);
    }

    [TestCase]
    public static void AMundaneCardShowsAFillerFlavorSentence()
    {
        var plan = CardLookPlanner.Plan(new CardSignature(), 3, Unmatched);

        Assertions.AssertString(plan.Flavor).IsEqual(FlavorText.For(new CardSignature(), 3));
        Assertions.AssertBool(FlavorText.Filler.Contains(plan.Flavor)).IsTrue();
    }

    [TestCase]
    public static void ARareCardNeedsItsBevelMapForTheRarityEffect()
    {
        var rare = new CardSignature(new[] { 0.95f, -0.92f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f });

        var plan = CardLookPlanner.Plan(rare, null, Unmatched);

        Assertions.AssertThat(plan.Rarity).IsEqual(CardRarity.Rare);
        Assertions.AssertThat(plan.ArtEffects.Rarity).IsEqual(CardEffectMapping.RarityEffectFor(CardRarity.Rare));
        Assertions.AssertBool(plan.ArtEffects.NeedsBevelMap).IsTrue();
        Assertions.AssertThat(plan.ArtEffects.Condition)
            .IsEqual(CardEffectMapping.ConditionEffectFor(CardEffectMapping.IntensityOf(rare.Elements)));
    }
}
