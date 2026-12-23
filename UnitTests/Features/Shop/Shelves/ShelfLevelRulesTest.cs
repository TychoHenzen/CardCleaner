using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Shelves;

[TestSuite]
public class ShelfLevelRulesTest
{
    [TestCase]
    public void APersonStandsInFrontOfTheShelfOnItsFloor()
    {
        var stand = ShelfLevelRules.StandPoint(new Vector3(2f, 1.4f, 5f), new Vector3(0f, 0f, 1f), 0.1f);

        AssertThat(stand).IsEqual(new Vector3(2f, 0.1f, 5f - ShelfLevelRules.StandMeters));
    }

    [TestCase]
    public void AnAimOverTheNearestStockedSeatHitsStock()
    {
        (Vector3, bool)[] seats = [(new Vector3(0f, 1f, 0f), true), (new Vector3(1f, 1f, 0f), false)];

        AssertThat(ShelfLevelRules.PartAt(seats, new Vector3(0.2f, 3f, 0f))).IsEqual(AimPart.Stock);
        AssertThat(ShelfLevelRules.PartAt(seats, new Vector3(0.9f, 0f, 0f))).IsEqual(AimPart.Space);
    }

    [TestCase]
    public void AnAimOverALevelWithNoSeatsHitsSpace()
    {
        AssertThat(ShelfLevelRules.PartAt([], Vector3.Zero)).IsEqual(AimPart.Space);
    }

    [TestCase]
    public void AStockTheShelfNeverTakesOrNonFreeStockIsLeftAlone()
    {
        AssertThat(ShelfLevelRules.OnEntry(ShelfKind.CardShelf, StockKind.Booster, true, true))
            .IsEqual(BoardEntry.Ignore);
        AssertThat(ShelfLevelRules.OnEntry(ShelfKind.CardShelf, StockKind.Card, false, true))
            .IsEqual(BoardEntry.Ignore);
        AssertThat(ShelfLevelRules.OnEntry(ShelfKind.CardShelf, null, true, true)).IsEqual(BoardEntry.Ignore);
    }

    [TestCase]
    public void AStockTheLevelTakesIsLockedAndOneItCannotIsEjected()
    {
        AssertThat(ShelfLevelRules.OnEntry(ShelfKind.CardShelf, StockKind.Card, true, true)).IsEqual(BoardEntry.Lock);
        AssertThat(ShelfLevelRules.OnEntry(ShelfKind.CardShelf, StockKind.Card, true, false)).IsEqual(BoardEntry.Eject);
    }

    [TestCase]
    public void ALevelThatHoldsStockHasRoomOnlyWhereASeatTakesOneMore()
    {
        AssertThat(ShelfLevelRules.HasRoom(true, true, false)).IsTrue();
        AssertThat(ShelfLevelRules.HasRoom(true, false, true)).IsFalse();
    }

    [TestCase]
    public void AnEmptyLevelHasRoomWhereAnySeatHasCapacity()
    {
        AssertThat(ShelfLevelRules.HasRoom(false, false, true)).IsTrue();
        AssertThat(ShelfLevelRules.HasRoom(false, true, false)).IsFalse();
    }

    [TestCase]
    public void NoSeatWithRoomMayComeBeforeASeatThatHoldsStock()
    {
        AssertThat(ShelfLevelRules.IsFilledInOrder([(true, false), (true, true), (false, true)])).IsTrue();
        AssertThat(ShelfLevelRules.IsFilledInOrder([(true, true), (true, true)])).IsFalse();
        AssertThat(ShelfLevelRules.IsFilledInOrder([(false, true), (false, true)])).IsTrue();
        AssertThat(ShelfLevelRules.IsFilledInOrder([])).IsTrue();
    }
}
