using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     What the hand takes and what fills it, and what its right button does to a container; the order and capacity of
///     the held items are <see cref="HandItemsTest" />'s.
/// </summary>
[TestSuite]
public class HandRulesTest
{
    [TestCase]
    public static void ABoxABoosterBoxAndAPileFillTheHand()
    {
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.CardboardBox))).IsTrue();
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.BoosterBox))).IsTrue();
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.Pile, 101))).IsTrue();
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.Card))).IsFalse();
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.Booster))).IsFalse();
        AssertBool(HandRules.IsExclusive(new HeldItem(HeldKind.Other))).IsFalse();
    }

    [TestCase]
    public static void TheHandTakesCardsSealedContainersAndPilesOnly()
    {
        AssertBool(HandRules.Takes(new HeldItem(HeldKind.Card))).IsTrue();
        foreach (var container in new[] { HeldKind.Booster, HeldKind.BoosterBox, HeldKind.CardboardBox })
        {
            AssertBool(HandRules.Takes(new HeldItem(container))).IsTrue();
            AssertBool(HandRules.Takes(new HeldItem(container, Opened: true))).IsFalse();
        }

        AssertBool(HandRules.Takes(new HeldItem(HeldKind.Pile, 150))).IsTrue();
        AssertBool(HandRules.Takes(new HeldItem(HeldKind.Pile))).IsFalse();
        // A deck is never carried whole.
        AssertBool(HandRules.Takes(new HeldItem(HeldKind.Other))).IsFalse();
    }

    [TestCase]
    public static void TheRightButtonSwingsABoxEmptiesABoosterBoxAndOpensABooster()
    {
        AssertThat(HandRules.UseOf(CardContainerKind.Box)).IsEqual(ContainerUse.SwingLid);
        AssertThat(HandRules.UseOf(CardContainerKind.Pack)).IsEqual(ContainerUse.EmptyIntoHand);
        AssertThat(HandRules.UseOf(CardContainerKind.Booster)).IsEqual(ContainerUse.OpenInHand);
    }
}
