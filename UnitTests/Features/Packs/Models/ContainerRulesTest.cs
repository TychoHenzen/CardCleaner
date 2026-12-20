using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class ContainerRulesTest
{
    [TestCase]
    public static void OnlyACardboardBoxHasFlaps()
    {
        AssertThat(ContainerRules.HasLid(CardContainerKind.Box)).IsTrue();
        AssertThat(ContainerRules.HasLid(CardContainerKind.Pack)).IsFalse();
        AssertThat(ContainerRules.HasLid(CardContainerKind.Booster)).IsFalse();
    }

    [TestCase]
    public static void ABoosterNeedsASpawnerAndAWayToRollItsCardsButABoxOnlyNeedsItsChildScene()
    {
        const CardContainerKind booster = CardContainerKind.Booster;

        AssertThat(ContainerRules.HasContents(booster, true, true, false, false, false)).IsTrue();
        AssertThat(ContainerRules.HasContents(booster, true, false, true, false, false)).IsTrue();
        AssertThat(ContainerRules.HasContents(booster, true, false, false, true, false)).IsTrue();
        // No generator, no seed and no random source: it stays closed, as it did before seeds existed.
        AssertThat(ContainerRules.HasContents(booster, true, false, false, false, true)).IsFalse();
        AssertThat(ContainerRules.HasContents(booster, false, true, true, true, true)).IsFalse();
        AssertThat(ContainerRules.HasContents(CardContainerKind.Pack, false, false, false, false, true)).IsTrue();
        AssertThat(ContainerRules.HasContents(CardContainerKind.Pack, true, true, true, true, false)).IsFalse();
        AssertThat(ContainerRules.HasContents(CardContainerKind.Box, false, false, false, false, true)).IsTrue();
    }

    [TestCase]
    public static void ACardboardBoxCanAlwaysBeCarriedUnlessHeldOrOpened()
    {
        AssertThat(ContainerRules.CanInteract(CardContainerKind.Box, false, false, false)).IsTrue();
        AssertThat(ContainerRules.CanInteract(CardContainerKind.Pack, false, false, false)).IsFalse();
        AssertThat(ContainerRules.CanInteract(CardContainerKind.Pack, false, false, true)).IsTrue();
        AssertThat(ContainerRules.CanInteract(CardContainerKind.Booster, false, true, true)).IsFalse();
        AssertThat(ContainerRules.CanInteract(CardContainerKind.Booster, true, false, true)).IsFalse();
    }

    [TestCase]
    public static void AContainerHoldsEightItemsUnlessABoxCountsWhatItStores()
    {
        AssertThat(ContainerRules.Remaining(null)).IsEqual(8);
        AssertThat(ContainerRules.Remaining(0)).IsEqual(0);
        AssertThat(ContainerRules.Remaining(37)).IsEqual(37);
    }

    [TestCase]
    public static void FlapsAndTakingOneNeedAnUnopenedBoxThatIsOpen()
    {
        AssertThat(ContainerRules.CanSetLid(CardContainerKind.Box, false)).IsTrue();
        AssertThat(ContainerRules.CanSetLid(CardContainerKind.Box, true)).IsFalse();
        AssertThat(ContainerRules.CanSetLid(CardContainerKind.Pack, false)).IsFalse();
        AssertThat(ContainerRules.CanTakeOne(true, false)).IsTrue();
        AssertThat(ContainerRules.CanTakeOne(false, false)).IsFalse();
        AssertThat(ContainerRules.CanTakeOne(true, true)).IsFalse();
    }

    [TestCase]
    public static void OnlyAHeldUnopenedBoosterBoxEmptiesAndOnlyAHeldUnopenedBoosterOpens()
    {
        AssertThat(ContainerRules.CanEmptyIntoHand(CardContainerKind.Pack, false, true, true)).IsTrue();
        AssertThat(ContainerRules.CanEmptyIntoHand(CardContainerKind.Pack, false, false, true)).IsFalse();
        AssertThat(ContainerRules.CanEmptyIntoHand(CardContainerKind.Pack, true, true, true)).IsFalse();
        AssertThat(ContainerRules.CanEmptyIntoHand(CardContainerKind.Pack, false, true, false)).IsFalse();
        AssertThat(ContainerRules.CanEmptyIntoHand(CardContainerKind.Booster, false, true, true)).IsFalse();
        AssertThat(ContainerRules.CanOpenInHand(CardContainerKind.Booster, false, true, true)).IsTrue();
        AssertThat(ContainerRules.CanOpenInHand(CardContainerKind.Booster, true, true, true)).IsFalse();
        AssertThat(ContainerRules.CanOpenInHand(CardContainerKind.Booster, false, false, true)).IsFalse();
        AssertThat(ContainerRules.CanOpenInHand(CardContainerKind.Booster, false, true, false)).IsFalse();
        AssertThat(ContainerRules.CanOpenInHand(CardContainerKind.Pack, false, true, true)).IsFalse();
    }
}
