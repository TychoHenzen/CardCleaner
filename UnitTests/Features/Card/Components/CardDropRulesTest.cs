using System.Linq;
using CardCleaner.Scripts.Features.Card.Components;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class CardDropRulesTest
{
    [TestCase]
    public static void AimingADropNeedsHeldItems()
    {
        AssertThat(CardDropRules.CanStart(3, false)).IsTrue();
        AssertThat(CardDropRules.CanStart(0, false)).IsFalse();
    }

    [TestCase]
    public static void AimingADropWaitsForABoosterThatOpensInTheHand()
    {
        AssertThat(CardDropRules.CanStart(2, true)).IsFalse();
    }

    [TestCase]
    public static void XDropsTheFrontItemOnlyWhenItIsACard()
    {
        AssertThat(CardDropRules.CanDropSingle(false, true)).IsTrue();
        AssertThat(CardDropRules.CanDropSingle(false, false)).IsFalse();
    }

    [TestCase]
    public static void XDoesNothingWhileADropIsAimed()
    {
        AssertThat(CardDropRules.CanDropSingle(true, true)).IsFalse();
    }

    [TestCase]
    public static void ThePreviewFollowsOnlyWhileADropIsAimedWithItemsHeld()
    {
        AssertThat(CardDropRules.ShouldUpdatePreview(true, 1)).IsTrue();
        AssertThat(CardDropRules.ShouldUpdatePreview(false, 1)).IsFalse();
        AssertThat(CardDropRules.ShouldUpdatePreview(true, 0)).IsFalse();
    }

    [TestCase]
    public static void ACompletedDropLetsGoOfTheLastCardFirst()
    {
        AssertThat(CardDropRules.ReleaseOrder(3).ToArray()).IsEqual(new[] { 2, 1, 0 });
        AssertThat(CardDropRules.ReleaseOrder(0).ToArray()).IsEmpty();
    }
}
