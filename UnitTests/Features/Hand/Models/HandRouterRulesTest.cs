using CardCleaner.Scripts.Features.Hand.Models;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>The hand router's choices: the right button, when a click may move something and which hints show.</summary>
[TestSuite]
public class HandRouterRulesTest
{
    private static RightButton Press(bool pressed, bool opening, bool takesPile, bool container) =>
        HandRouterRules.RightPress(pressed, opening, () => takesPile, () => container);

    [TestCase]
    public static void ReleasingTheButtonCompletesTheDropEvenWhileABoosterOpens()
    {
        AssertThat(Press(false, true, true, true)).IsEqual(RightButton.CompleteDrop);
    }

    [TestCase]
    public static void APressDoesNothingWhileABoosterOpens()
    {
        AssertThat(Press(true, true, true, true)).IsEqual(RightButton.Nothing);
    }

    [TestCase]
    public static void APressTakesAPileWithShiftElseUsesTheContainerElseAimsADrop()
    {
        AssertThat(Press(true, false, true, false)).IsEqual(RightButton.TakePile);
        AssertThat(Press(true, false, false, true)).IsEqual(RightButton.UseFront);
        AssertThat(Press(true, false, false, false)).IsEqual(RightButton.AimDrop);
    }

    [TestCase]
    public static void AClickMovesSomethingOnlyWithNoBoosterOpeningAndNoDropAimed()
    {
        AssertBool(HandRouterRules.CanClick(false, false)).IsTrue();
        AssertBool(HandRouterRules.CanClick(true, false)).IsFalse();
        AssertBool(HandRouterRules.CanClick(false, true)).IsFalse();
    }

    [TestCase]
    public static void NoHintShowsWhileABoosterOpensAndTheStateIsNotRead()
    {
        var reads = 0;
        HandHintState State()
        {
            reads++;
            return new HandHintState(null, 2, 2);
        }

        AssertThat(HandRouterRules.Hints(true, State)).IsNull();
        AssertThat(reads).IsEqual(0);
        AssertThat(HandRouterRules.Hints(false, State)!.Count).IsGreater(0);
    }

    [TestCase]
    public static void AShiftClickTakesManyFromTwoItemsUp()
    {
        AssertBool(HandRouterRules.TakesMany(2)).IsTrue();
        AssertBool(HandRouterRules.TakesMany(1)).IsFalse();
        AssertBool(HandRouterRules.TakesMany(0)).IsFalse();
    }
}
