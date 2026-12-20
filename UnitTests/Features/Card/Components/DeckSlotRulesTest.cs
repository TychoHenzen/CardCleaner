using System;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class DeckSlotRulesTest
{
    private static readonly Vector3 Stack = new(0f, 0.02f, 0f);

    [TestCase]
    public static void ACardShelfStacksCardsUpToItsCapacity()
    {
        AssertThat(DeckSlotRules.SeatsFor(ShelfKind.CardShelf, 5, StockKind.Card)).IsEqual(5);
        AssertThat(DeckSlotRules.SeatsFor(ShelfKind.CardShelf, 3, StockKind.Card)).IsEqual(3);
    }

    [TestCase]
    public static void AnEmptySlotHasRoomOnlyWhenItHasSeats()
    {
        AssertThat(DeckSlotRules.HasRoom(ShelfKind.CardShelf, 5, 0, null)).IsTrue();
        AssertThat(DeckSlotRules.HasRoom(ShelfKind.CardShelf, 0, 0, null)).IsFalse();
    }

    [TestCase]
    public static void AFullSlotHasNoRoom()
    {
        AssertThat(DeckSlotRules.HasRoom(ShelfKind.CardShelf, 2, 2, StockKind.Card)).IsFalse();
        AssertThat(DeckSlotRules.HasRoom(ShelfKind.CardShelf, 2, 1, StockKind.Card)).IsTrue();
    }

    [TestCase]
    public static void ASlotHoldsOneKindOfStockAtATime()
    {
        AssertThat(DeckSlotRules.HasRoomFor(ShelfKind.CardShelf, 5, 1, StockKind.Card, StockKind.Box)).IsFalse();
        AssertThat(DeckSlotRules.HasRoomFor(ShelfKind.CardShelf, 5, 1, StockKind.Card, StockKind.Card)).IsTrue();
        AssertThat(DeckSlotRules.HasRoomFor(ShelfKind.CardShelf, 5, 0, null, StockKind.Card)).IsTrue();
    }

    [TestCase]
    public static void ACardShelfTakesCardsAndNothingElse()
    {
        AssertThat(DeckSlotRules.CanTake(ShelfKind.CardShelf, 5, 0, null, StockKind.Card)).IsTrue();
        AssertThat(DeckSlotRules.CanTake(ShelfKind.CardShelf, 5, 0, null, StockKind.Box)).IsFalse();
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
        var entry = DeckSlotRules.Entry(true, false, StockKind.Card, true, false, ShelfKind.CardShelf, 5, 1,
            StockKind.Card);

        AssertThat(entry).IsEqual(SlotEntry.Lock);
    }

    [TestCase]
    public static void FreeStockWithoutRoomIsEjected()
    {
        var entry = DeckSlotRules.Entry(true, false, StockKind.Card, true, false, ShelfKind.CardShelf, 2, 2,
            StockKind.Card);

        AssertThat(entry).IsEqual(SlotEntry.Eject);
    }

    [TestCase]
    public static void AShelfLevelThatHandlesEntriesItselfIgnoresThem()
    {
        var entry = DeckSlotRules.Entry(false, false, StockKind.Card, true, false, ShelfKind.CardShelf, 5, 0, null);

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void AnEntryWhileAnotherIsBeingLockedIsIgnored()
    {
        var entry = DeckSlotRules.Entry(true, true, StockKind.Card, true, false, ShelfKind.CardShelf, 5, 0, null);

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void StockTheShelfRefusesIsIgnoredEvenWithRoom()
    {
        var entry = DeckSlotRules.Entry(true, false, StockKind.Box, true, false, ShelfKind.CardShelf, 5, 0, null);

        AssertThat(entry).IsEqual(SlotEntry.Ignore);
    }

    [TestCase]
    public static void ABodyAlreadyHereOrNotFreeOrNotStockIsIgnored()
    {
        var kind = ShelfKind.CardShelf;

        AssertThat(DeckSlotRules.Entry(true, false, StockKind.Card, true, true, kind, 5, 1, StockKind.Card))
            .IsEqual(SlotEntry.Ignore);
        AssertThat(DeckSlotRules.Entry(true, false, StockKind.Card, false, false, kind, 5, 0, null))
            .IsEqual(SlotEntry.Ignore);
        AssertThat(DeckSlotRules.Entry(true, false, null, true, false, kind, 5, 0, null)).IsEqual(SlotEntry.Ignore);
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
