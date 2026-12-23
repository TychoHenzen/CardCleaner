using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Tests.Features.Card.Models;

[TestSuite]
public class CardTypeMathTest
{
    private static CardSignature Residual(params float[] first)
    {
        var elements = new float[8];
        first.CopyTo(elements, 0);
        return new CardSignature(elements);
    }

    [TestCase]
    public static void ASignatureWithinTheRadiusMatches()
    {
        AssertThat(CardTypeMath.CanMatch(0.2f, -1f, 0.5f)).IsTrue();
        AssertThat(CardTypeMath.CanMatch(0.5f, -1f, 0.5f)).IsTrue();
    }

    [TestCase]
    public static void ASignatureOutsideTheRadiusDoesNotMatch()
    {
        AssertThat(CardTypeMath.CanMatch(1.4f, -1f, 0.5f)).IsFalse();
    }

    [TestCase]
    public static void AMaxDistanceAboveZeroReplacesTheRadius()
    {
        AssertThat(CardTypeMath.CanMatch(1.4f, 2f, 0.5f)).IsTrue();
        AssertThat(CardTypeMath.CanMatch(0.4f, 0.1f, 0.5f)).IsFalse();
        AssertThat(CardTypeMath.CanMatch(0.4f, 0f, 0.5f)).IsTrue();
    }

    [TestCase]
    public static void AnExactMatchWeighsOneAndCloserWeighsMore()
    {
        AssertThat(CardTypeMath.MatchWeight(0f, 0.5f)).IsEqual(1f);
        AssertThat(CardTypeMath.MatchWeight(0.1f, 0.5f)).IsLess(1f);
        AssertThat(CardTypeMath.MatchWeight(0.1f, 0.5f)).IsGreater(CardTypeMath.MatchWeight(0.4f, 0.5f));
    }

    [TestCase]
    public static void ASignatureOutsideTheRadiusWeighsNothing()
    {
        AssertThat(CardTypeMath.MatchWeight(0.6f, 0.5f)).IsEqual(0f);
    }

    [TestCase]
    public static void TheWeightIsTheInverseOfOnePlusTheDistance()
    {
        AssertThat(CardTypeMath.MatchWeight(0.25f, 0.5f)).IsEqualApprox(0.8f, 1e-6f);
    }

    [TestCase]
    public static void UnusualnessIsATotalDeviationOverFourCappedAtOne()
    {
        AssertThat(CardTypeMath.Unusualness(Residual())).IsEqual(0f);
        AssertThat(CardTypeMath.Unusualness(Residual(1f, -1f))).IsEqualApprox(0.5f, 1e-6f);
        AssertThat(CardTypeMath.Unusualness(Residual(1f, 1f, 1f, 1f, 1f, 1f))).IsEqual(1f);
    }

    [TestCase]
    public static void ASignatureCloseToTheBaseKeepsTheBaseRarity()
    {
        AssertThat(CardTypeMath.ActualRarity(CardRarity.Common, Residual(-0.1f))).IsEqual(CardRarity.Common);
    }

    [TestCase]
    public static void AnUnusualSignatureRaisesTheRarity()
    {
        var rarity = CardTypeMath.ActualRarity(CardRarity.Common, Residual(1f, 1f, 1f, 1f));

        AssertThat((int)rarity).IsGreater((int)CardRarity.Common);
    }

    [TestCase]
    public static void TheRaiseIsAtMostTwoLevels()
    {
        var rarity = CardTypeMath.ActualRarity(CardRarity.Common, Residual(1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f));

        AssertThat((int)rarity).IsEqual((int)CardRarity.Common + 2);
    }

    [TestCase]
    public static void TheRarityNeverPassesLegendary()
    {
        var rarity = CardTypeMath.ActualRarity(CardRarity.Legendary, Residual(1f, 1f, 1f, 1f));

        AssertThat(rarity).IsEqual(CardRarity.Legendary);
    }

    [TestCase]
    public static void ACommonCardWithNoPowerIsWorthItsBaseValue()
    {
        AssertThat(CardTypeMath.ActualValue(10f, CardRarity.Common, 0f)).IsEqual(10f);
    }

    [TestCase]
    public static void ALegendaryCardIsWorthFiveTimesTheBaseValue()
    {
        AssertThat(CardTypeMath.ActualValue(10f, CardRarity.Legendary, 0f)).IsEqual(50f);
    }

    [TestCase]
    public static void PowerRaisesTheValueByHalfItsModifier()
    {
        AssertThat(CardTypeMath.ActualValue(10f, CardRarity.Common, 1f)).IsEqualApprox(15f, 1e-5f);
    }
}
