using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class OrderingRulesTest
{
    [TestCase]
    public static void AnOrderThatCanBeDeliveredIsNotRefused()
    {
        AssertThat(OrderingRules.Refusal(true, 100, true, true, true, true)).IsNull();
    }

    [TestCase]
    public static void AnItemWithoutASceneOrAPositivePriceIsInvalid()
    {
        AssertThat(OrderingRules.Refusal(false, 100, true, true, true, true)).IsEqual(OrderStatus.InvalidItem);
        AssertThat(OrderingRules.Refusal(true, 0, true, true, true, true)).IsEqual(OrderStatus.InvalidItem);
    }

    [TestCase]
    public static void ALockedItemIsRefusedWhateverElseIsMissing()
    {
        AssertThat(OrderingRules.Refusal(true, 5000, false, false, false, false)).IsEqual(OrderStatus.Locked);
    }

    [TestCase]
    public static void WithoutAProgressionServiceEveryItemIsLocked()
    {
        AssertThat(OrderingRules.Refusal(true, 100, null, true, true, true)).IsEqual(OrderStatus.Locked);
    }

    [TestCase]
    public static void WithoutADeliveryPointAParentOrMoneyThereIsNowhereToDeliver()
    {
        AssertThat(OrderingRules.Refusal(true, 100, true, false, true, true)).IsEqual(OrderStatus.NoDeliveryPoint);
        AssertThat(OrderingRules.Refusal(true, 100, true, true, false, true)).IsEqual(OrderStatus.NoDeliveryPoint);
        AssertThat(OrderingRules.Refusal(true, 100, true, true, true, false)).IsEqual(OrderStatus.NoDeliveryPoint);
    }

    [TestCase]
    public static void TheLogLinesNameTheItemAndWhatHappened()
    {
        AssertThat(OrderingRules.Rejected("crate", OrderStatus.Locked)).IsEqual("Order rejected: crate (Locked)");
        AssertThat(OrderingRules.Succeeded("crate", 100, 200))
            .IsEqual("Order succeeded: crate for 100, balance now 200");
    }
}
