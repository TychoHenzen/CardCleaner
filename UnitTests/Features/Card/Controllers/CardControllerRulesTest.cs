using CardCleaner.Scripts.Features.Card.Controllers;

namespace CardCleaner.Tests.Features.Card.Controllers;

[TestSuite]
public class CardControllerRulesTest
{
    [TestCase]
    public static void ACardHeldInTheHandOffersNoClick()
    {
        AssertThat(CardControllerRules.CanInteract(false)).IsTrue();
        AssertThat(CardControllerRules.CanInteract(true)).IsFalse();
    }

    [TestCase]
    public static void ACardIsSavedUnderItsInstanceId()
    {
        AssertThat(CardControllerRules.UniqueId(1234)).IsEqual("card_1234");
    }

    [TestCase]
    public static void AFaceWinsOverTheOtherReadings()
    {
        AssertThat(CardControllerRules.PartOf(true, true, true)).IsEqual(CardPart.Face);
    }

    [TestCase]
    public static void ANodeThatIsNoCardComponentIsNotAPart()
    {
        AssertThat(CardControllerRules.PartOf(false, false, false)).IsEqual(CardPart.Other);
        AssertThat(CardControllerRules.PartOf(false, false, true)).IsEqual(CardPart.Other);
    }

    [TestCase]
    public static void AComponentThatActsEachPhysicsFrameIsToldApart()
    {
        AssertThat(CardControllerRules.PartOf(false, true, false)).IsEqual(CardPart.Component);
        AssertThat(CardControllerRules.PartOf(false, true, true)).IsEqual(CardPart.PhysicsComponent);
    }

    [TestCase]
    public static void TheSavedKeysAreTheOnesOldSavesWereWrittenWith()
    {
        AssertThat(CardControllerRules.SignatureKey).IsEqual("signature");
        AssertThat(CardControllerRules.LookSeedKey).IsEqual("lookSeed");
        AssertThat(CardControllerRules.PositionKey).IsEqual("position");
        AssertThat(CardControllerRules.RotationKey).IsEqual("rotation");
    }
}
