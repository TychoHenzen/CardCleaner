using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Packs.Services;
using CardCleaner.Scripts.Core.Randomness;

namespace CardCleaner.Tests.Features.Packs.Services;

/// <summary>
/// What one booster or box of CardPackGenerator holds, and that a seed reproduces it. The special cards over hundreds
/// of boxes are checked in <see cref="CardPackGeneratorSpecialCardTest" />.
/// </summary>
[TestSuite]
public class CardPackGeneratorTest
{
    private const ulong Seed = 20240531;

    private static CardPackGenerator Seeded(ulong seed) => new(RandomSources.Create(seed));

    [TestCase]
    public static void BoosterHoldsEightCards()
    {
        AssertThat(Seeded(Seed).OpenBooster().Length).IsEqual(8);
    }

    [TestCase]
    public static void BoxHoldsFiveHundredAndTwelveCards()
    {
        AssertThat(Seeded(Seed).OpenBox().Length).IsEqual(CardContainerLayout.CardsPerBox);
    }

    [TestCase]
    public static void CommonCardsHaveAnAllZeroSignature()
    {
        var common = Seeded(Seed).OpenBox().Where(c => !c.HasMagicalPotential()).ToArray();

        AssertThat(common.Length).IsGreater(0);
        foreach (var card in common)
            AssertThat(card.Elements).IsEqual(new float[8]);
    }

    [TestCase]
    public static void SameSeedReproducesTheSamePositionsOfSpecialCards()
    {
        static int[] SpecialPositions(CardPackGenerator generator) =>
            generator.OpenBox().Select((c, i) => (c, i)).Where(t => t.c.HasMagicalPotential()).Select(t => t.i)
                .ToArray();

        // Twenty boxes hold about twenty special cards, so the comparison is not vacuous.
        var first = Seeded(Seed);
        var second = Seeded(Seed);
        var specialSeen = 0;
        for (var box = 0; box < 20; box++)
        {
            var a = SpecialPositions(first);
            var b = SpecialPositions(second);
            AssertThat(a).IsEqual(b);
            specialSeen += a.Length;
        }

        AssertThat(specialSeen).IsGreater(0);
    }

    [TestCase]
    public static void SeededRunsProduceIdenticalSignatures()
    {
        var a = Seeded(Seed).OpenBox().Select(c => c.Elements).ToArray();
        var b = Seeded(Seed).OpenBox().Select(c => c.Elements).ToArray();

        for (var i = 0; i < a.Length; i++)
            AssertThat(a[i]).IsEqual(b[i]);
    }

    [TestCase]
    public static void CommonSignatureHasNoMagicalPotential()
    {
        AssertThat(CardPackGenerator.CommonSignature().HasMagicalPotential()).IsFalse();
    }

    [TestCase]
    public static void SignatureWithAnyNonZeroElementHasMagicalPotential()
    {
        for (var i = 0; i < 8; i++)
            AssertThat(new CardSignature().With(i, 0.4f).HasMagicalPotential()).IsTrue();
    }
}
