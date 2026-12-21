using System;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Features.Packs.Services;

namespace CardCleaner.Tests.Features.Packs.Services;

/// <summary>
/// The special cards over hundreds of boxes. Each check counts the cards that break it and asserts once, and the seeded
/// run is drawn once: per-card assertions cost most of a second of the unit tier's 10 s budget (#514).
/// </summary>
[TestSuite]
public class CardPackGeneratorSpecialCardTest
{
    private const ulong Seed = 20240531;
    private const int BoxesForRateCheck = 400;
    private const int CardsPerBox = 512;

    /// <summary>About 4 standard deviations of the special count over <see cref="BoxesForRateCheck" /> boxes.</summary>
    private const double RateTolerance = 0.20;

    // The rate and signature checks read the same cards, so the seeded run is drawn once for the suite.
    private static readonly Lazy<CardSignature[]> SeededRunCards = new(() =>
    {
        var generator = Seeded(Seed);
        return Enumerable.Range(0, BoxesForRateCheck).SelectMany(_ => generator.OpenBox()).ToArray();
    });

    private static CardPackGenerator Seeded(ulong seed) => new(RandomSources.Create(seed));

    [TestCase]
    public static void SpecialOddsAreOneInTwoHundred()
    {
        AssertThat(CardPackGenerator.SpecialCardOdds).IsEqual(200);
    }

    [TestCase]
    public static void SeededSpecialRateIsWithinToleranceOfOneInTwoHundred()
    {
        var specials = SeededRunCards.Value.Count(c => c.HasMagicalPotential());

        var expected = BoxesForRateCheck * CardsPerBox / CardPackGenerator.SpecialCardOdds;
        AssertThat(specials).IsBetween(
            (int)(expected * (1 - RateTolerance)),
            (int)(expected * (1 + RateTolerance)));
    }

    [TestCase]
    public static void SpecialCardsHaveANonZeroSignature()
    {
        var special = SeededRunCards.Value.Where(c => c.HasMagicalPotential()).ToArray();

        AssertThat(special.Length).IsGreater(0);
        AssertThat(special.Count(c => c.Elements.All(e => e == 0f))).IsEqual(0);
    }

    [TestCase]
    public static void EveryPackCardStaysUnderTheFaintCapAndRatesCommon()
    {
        // One box from each of the seeds 1 to 400. Every box has a generator of its own, so they open side by side.
        var cards = Enumerable.Range(1, 400).AsParallel().SelectMany(seed => Seeded((ulong)seed).OpenBox()).ToArray();

        var overCap = cards.AsParallel().Count(c => !c.Elements.All(e => Math.Abs(e) <= SignatureRandom.FaintCap));
        var notCommon = cards.AsParallel()
            .Count(c => SignatureCardHelper.DetermineRarity(new[] { c }) != CardRarity.Common);
        AssertThat(overCap).IsEqual(0);
        AssertThat(notCommon).IsEqual(0);

        // About 1000 faint cards are drawn, so the cap is checked on real faint cards, not only on mundane ones.
        AssertThat(cards.Count(c => c.HasMagicalPotential())).IsGreater(500);
    }
}
