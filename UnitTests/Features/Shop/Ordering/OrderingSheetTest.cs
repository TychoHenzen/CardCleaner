using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class OrderingSheetTest
{
    [TestCase]
    public static void TheBalanceAndTheItemRowsReadAsTheScreensShowThem()
    {
        AssertThat(OrderingSheet.Balance(150)).IsEqual("Balance: 150");
        AssertThat(OrderingSheet.ItemRow("Booster", 2)).IsEqual("Booster  -  2");
        AssertThat(OrderingSheet.CardPrice(40)).IsEqual("$40");
        AssertThat(OrderingSheet.CartRow("Cheap", 3)).IsEqual("Cheap x3");
        AssertThat(OrderingSheet.CartTotal(24)).IsEqual("Total: 24");
    }

    [TestCase]
    public static void TheTerminalTellsEachOutcomeOfAnOrderInItsOwnWords()
    {
        AssertThat(OrderingSheet.TerminalOutcome(OrderStatus.Success, "Box"))
            .IsEqual("Ordered Box. It is at the delivery point.");
        AssertThat(OrderingSheet.TerminalOutcome(OrderStatus.InsufficientFunds, "Box"))
            .IsEqual("Not enough money for Box.");
        AssertThat(OrderingSheet.TerminalOutcome(OrderStatus.DeliveryFull, "Box"))
            .IsEqual("The delivery area is full. There is no room left for another item.");
        AssertThat(OrderingSheet.TerminalOutcome(OrderStatus.Locked, "Box"))
            .IsEqual("Box is locked. Reach a higher shop level to order it.");
        AssertThat(OrderingSheet.TerminalOutcome(OrderStatus.NoDeliveryPoint, "Box"))
            .IsEqual("Box cannot be ordered right now.");
    }

    [TestCase]
    public static void ACardWithoutAThumbnailShowsTheFirstLetterOfItsName()
    {
        AssertThat(OrderingSheet.CardInitial("booster")).IsEqual("B");
        AssertThat(OrderingSheet.CardInitial("")).IsEqual("?");
        AssertThat(OrderingSheet.CardInitial(null)).IsEqual("?");
    }

    [TestCase]
    public static void ALockedButtonNamesTheLevelOrSaysUnavailable()
    {
        AssertThat(OrderingSheet.LockLabel(3)).IsEqual("Level 3");
        AssertThat(OrderingSheet.LockLabel(null)).IsEqual("Unavailable");
    }

    [TestCase]
    public static void ARunThatStopsSaysHowManyWereDeliveredAndWhy()
    {
        AssertThat(OrderingSheet.CartStopped(1, 3, OrderStatus.InsufficientFunds))
            .IsEqual("Delivered 1 of 3. Not enough money.");
    }
}
