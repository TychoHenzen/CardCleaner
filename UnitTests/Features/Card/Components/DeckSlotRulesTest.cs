using System;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class DeckSlotRulesTest
{
    private static readonly Vector3 Stack = new(0f, 0.02f, 0f);

    // A card shelf slot of the given capacity holding count bodies of the held stock.
    private static SlotFill Fill(int capacity, int count, StockKind? held) =>
        new(ShelfKind.CardShelf, capacity, count, held);

    private static SlotArrival Arrival(StockKind? stock, bool free = true, bool alreadyHere = false) =>
        new(stock, free, alreadyHere);

    [TestCase]
    public static void ACardShelfStacksCardsUpToItsCapacity()
    {
        AssertThat(DeckSlotRules.SeatsFor(ShelfKind.CardShelf, 5, StockKind.Card)).IsEqual(5);
        AssertThat(DeckSlotRules.SeatsFor(ShelfKind.CardShelf, 3, StockKind.Card)).IsEqual(3);
    }

    [TestCase]
    public static void AnEmptySlotHasRoomOnlyWhenItHasSeats()
    {
        AssertThat(DeckSlotRules.HasRoom(Fill(5, 0, null))).IsTrue();
        AssertThat(DeckSlotRules.HasRoom(Fill(0, 0, null))).IsFalse();
    }

    [TestCase]
    public static void AFullSlotHasNoRoom()
    {
        AssertThat(DeckSlotRules.HasRoom(Fill(2, 2, StockKind.Card))).IsFalse();
        AssertThat(DeckSlotRules.HasRoom(Fill(2, 1, StockKind.Card))).IsTrue();
    }

    [TestCase]
    public static void ASlotHoldsOneKindOfStockAtATime()
    {
        AssertThat(DeckSlotRules.HasRoomFor(Fill(5, 1, StockKind.Card), StockKind.Box)).IsFalse();
        AssertThat(DeckSlotRules.HasRoomFor(Fill(5, 1, StockKind.Card), StockKind.Card)).IsTrue();
        AssertThat(DeckSlotRules.HasRoomFor(Fill(5, 0, null), StockKind.Card)).IsTrue();
    }

    [TestCase]
    public static void ACardShelfTakesCardsAndNothingElse()
    {
        AssertThat(DeckSlotRules.CanTake(Fill(5, 0, null), StockKind.Card)).IsTrue();
        AssertThat(DeckSlotRules.CanTake(Fill(5, 0, null), StockKind.Box)).IsFalse();
    }

    [TestCase]
    public static void AnItemOutOfPlayOrInASlotIsNotFree()
    {
        AssertThat(DeckSlotRules.IsFree(2, false)).IsTrue();
        AssertThat(DeckSlotRules.IsFree(0, false)).IsFalse();
        AssertThat(DeckSlotRules.IsFree(2, true)).IsFalse();
    }

    [TestCase]
    public static void FreeStockWithRoomLocks()
    {
        var entry = DeckSlotRules.Entry(true, false, Fill(5, 1, StockKind.Card), Arrival(StockKind.Card));

        AssertThat(entry).IsEqual(SlotEntry.Lock);
    }

    [TestCase]
    public static void FreeStockWithoutRoomIsEjected()
    {
        var entry = DeckSlotRules.Entry(true, false, Fill(2, 2, StockKind.Card), Arrival(StockKind.Card));

        AssertThat(entry).IsEqual(SlotEntry.Eject);
    }

    [TestCase]
    public static void AShelfLevelThatHandlesEntriesItselfIgnoresThem()
    {
        var entry = DeckSlotRules.Entry(false, false, Fill(5, 0, null), Arrival(StockKind.Card));

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void AnEntryWhileAnotherIsBeingLockedIsIgnored()
    {
        var entry = DeckSlotRules.Entry(true, true, Fill(5, 0, null), Arrival(StockKind.Card));

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void StockTheShelfRefusesIsIgnoredEvenWithRoom()
    {
        var entry = DeckSlotRules.Entry(true, false, Fill(5, 0, null), Arrival(StockKind.Box));

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void ABodyAlreadyHereOrNotFreeOrNotStockIsIgnored()
    {
        var fill = Fill(5, 1, StockKind.Card);

        AssertThat(DeckSlotRules.Entry(true, false, fill, Arrival(StockKind.Card, alreadyHere: true)))
            .IsEqual(SlotEntry.Ignore);
        AssertThat(DeckSlotRules.Entry(true, false, fill, Arrival(StockKind.Card, free: false)))
            .IsEqual(SlotEntry.Ignore);
        AssertThat(DeckSlotRules.Entry(true, false, fill, Arrival(null))).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void ASlotCanTakeOnlyAFreeNewArrivalItsShelfAcceptsAndHasRoomFor()
    {
        var fill = Fill(2, 1, StockKind.Card);

        AssertThat(DeckSlotRules.CanTake(fill, Arrival(StockKind.Card))).IsTrue();
        AssertThat(DeckSlotRules.CanTake(fill, Arrival(StockKind.Card, free: false))).IsFalse();
        AssertThat(DeckSlotRules.CanTake(fill, Arrival(StockKind.Card, alreadyHere: true))).IsFalse();
        AssertThat(DeckSlotRules.CanTake(fill, Arrival(null))).IsFalse();
        AssertThat(DeckSlotRules.CanTake(Fill(2, 0, null), Arrival(StockKind.Box))).IsFalse();
        AssertThat(DeckSlotRules.CanTake(Fill(2, 2, StockKind.Card), Arrival(StockKind.Card))).IsFalse();
    }

    [TestCase]
    public static void SeatsStackUpwardFromTheFirstSeatInTheSlotsOwnFrame()
    {
        var slot = new Transform3D(Basis.Identity, new Vector3(1f, 2f, 3f));

        var third = DeckSlotRules.SeatPosition(slot, new Vector3(0.1f, 0f, 0f), Stack, 2);

        AssertThat(third.IsEqualApprox(new Vector3(1.1f, 2.04f, 3f))).IsTrue();
    }

    [TestCase]
    public static void SeatsTurnWithTheSlot()
    {
        var slot = new Transform3D(new Basis(Vector3.Forward, MathF.PI / 2f), Vector3.Zero);

        var first = DeckSlotRules.SeatPosition(slot, new Vector3(1f, 0f, 0f), Stack, 0);

        AssertThat(first.IsEqualApprox(new Vector3(0f, -1f, 0f))).IsTrue();
    }

    [TestCase]
    public static void ThePointOnASeatFindsThatSeat()
    {
        var slot = Transform3D.Identity;
        var point = DeckSlotRules.SeatPosition(slot, Vector3.Zero, Stack, 3);

        AssertThat(DeckSlotRules.SeatAt(slot, Vector3.Zero, Stack, 5, point)).IsEqual(3);
    }

    [TestCase]
    public static void APointBesideTheShelfIsOnNoSeat()
    {
        AssertThat(DeckSlotRules.SeatAt(Transform3D.Identity, Vector3.Zero, Stack, 5, new Vector3(1f, 0f, 0f)))
            .IsNull();
    }

    [TestCase]
    public static void OnlyTheSeatsWithinCapacityCount()
    {
        var beyond = DeckSlotRules.SeatPosition(Transform3D.Identity, Vector3.Zero, new Vector3(0f, 0.2f, 0f), 4);

        AssertThat(DeckSlotRules.SeatAt(Transform3D.Identity, Vector3.Zero, new Vector3(0f, 0.2f, 0f), 3, beyond))
            .IsNull();
    }
}
