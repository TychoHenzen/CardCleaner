using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     The decisions of a left click: which store a target is, what Shift and an open box change, and the prompt that
///     names exactly what the click does. The transfer rule itself is <see cref="ItemTransferTest" />'s.
/// </summary>
[TestSuite]
public class HandClickRulesTest
{
    private static StoredItem Card(int look) => new StoredCard(null, look, null);

    [TestCase]
    public static void EachPieceOfFurnitureAndEachBundleIsAStoreKindOfItsOwn()
    {
        AssertThat(HandClickRules.KindOf(ShelfKind.CardShelf)).IsEqual(StoreKind.CardTable);
        AssertThat(HandClickRules.KindOf(ShelfKind.StorageRack)).IsEqual(StoreKind.StorageRack);
        AssertThat(HandClickRules.KindOf(ShelfKind.ProductShelf)).IsEqual(StoreKind.ShelfLevel);
        AssertThat(HandClickRules.KindOf(CardBundleKind.Deck)).IsEqual(StoreKind.Deck);
        AssertThat(HandClickRules.KindOf(CardBundleKind.Pile)).IsEqual(StoreKind.Pile);
    }

    [TestCase]
    public static void APlaceWithACardIsStockAndAnEmptyOneFreeSpace()
    {
        AssertThat(HandClickRules.PartOfPlace(1)).IsEqual(AimPart.Stock);
        AssertThat(HandClickRules.PartOfPlace(0)).IsEqual(AimPart.Space);
    }

    // Shift on a stocked place takes from the whole level; on an empty place, or with an open box in front, the place
    // stays the store.
    [TestCase]
    public static void ShiftWidensAStockedPlaceToItsLevelUnlessABoxIsTheSource()
    {
        AssertBool(HandClickRules.ShiftTakesLevel(new FakeStore(), 1)).IsTrue();
        AssertBool(HandClickRules.ShiftTakesLevel(new FakeStore(), 0)).IsFalse();
        AssertBool(HandClickRules.ShiftTakesLevel(new FakeBox(), 1)).IsFalse();
    }

    [TestCase]
    public static void TheRoomForAStoreIsTheRoomForItsNextItem()
    {
        var store = new FakeStore(Card(1));

        AssertThat(HandClickRules.RoomFor(store, _ => 7, 3)).IsEqual(7);
        AssertThat(HandClickRules.RoomFor(new FakeStore(), _ => 7, 3)).IsEqual(3);
    }

    [TestCase]
    public static void AClickOnStockNamesTheItemItTakesAndTheNamedPlaceItsCard()
    {
        var shelf = new FakeStore(Card(1), Card(2));

        var plain = HandClickRules.Store(new FakeStore(), shelf, StoreKind.ShelfLevel, AimPart.Stock, false, 5,
            () => null);
        var named = HandClickRules.Store(new FakeStore(), shelf, StoreKind.CardTable, AimPart.Stock, false, 5,
            () => "Rare card");

        AssertThat(plain.Decision).IsEqual(new TransferDecision(TransferMove.TakeOne, 1));
        AssertThat(plain.Prompt).IsEqual(TransferPrompt.For(plain.Decision, Card(2), StoreKind.ShelfLevel, 2));
        AssertString(named.Prompt).Contains("Rare card");
    }

    [TestCase]
    public static void APutNamesTheHandsFrontItemAndAPickUpNamesTheBox()
    {
        var put = HandClickRules.Store(new FakeStore(Card(1)), new FakeStore(), StoreKind.ShelfLevel, AimPart.Space,
            false, 5, () => "never");
        var pickUp = HandClickRules.Store(new FakeStore(), new FakeStore(Card(1)), StoreKind.OpenBox, AimPart.Space,
            false, 5, () => "never");

        AssertThat(put.Decision).IsEqual(new TransferDecision(TransferMove.Put, 1));
        AssertThat(put.Prompt).IsNotNull();
        AssertThat(pickUp.Decision.Move).IsEqual(TransferMove.PickUp);
        AssertThat(pickUp.Prompt).IsEqual(TransferPrompt.For(pickUp.Decision, null, StoreKind.OpenBox, 1));
    }

    [TestCase]
    public static void AShiftClickTakesAsManyAsFit()
    {
        var shelf = new FakeStore(Card(1), Card(2), Card(3));

        AssertThat(HandClickRules.ShiftTakes(new FakeStore(), shelf, StoreKind.ShelfLevel, AimPart.Stock, 2))
            .IsEqual(2);
        AssertThat(HandClickRules.ShiftTakes(new FakeStore(), shelf, StoreKind.ShelfLevel, AimPart.Stock, 0))
            .IsEqual(0);
    }

    [TestCase]
    public static void AClickOnNothingSetsTheHeldBoxesLastItemDownWhenItHasOne()
    {
        AssertBool(HandClickRules.OntoNothing(false, null).HasValue).IsFalse();
        AssertBool(HandClickRules.OntoNothing(false, new FakeStore()).HasValue).IsFalse();

        var click = HandClickRules.OntoNothing(false, new FakeStore(Card(1)))!.Value;

        AssertBool(click.ThrowsPile).IsFalse();
        AssertString(click.Prompt).IsNotEmpty();
    }

    [TestCase]
    public static void AClickOnNothingThrowsACarriedPileWhateverBoxThereIs()
    {
        var thrown = new HandClickRules.NothingClick(true, HandClickRules.ThrowPilePrompt);

        AssertThat(HandClickRules.OntoNothing(true, null)!.Value).IsEqual(thrown);
        AssertThat(HandClickRules.OntoNothing(true, new FakeStore(Card(1)))!.Value).IsEqual(thrown);
    }

    [TestCase]
    public static void TheTrashCanTakesAnEmptyHeldBoxOnly()
    {
        AssertString(HandClickRules.TrashPrompt(new FakeStore())).IsNotEmpty();
        AssertThat(HandClickRules.TrashPrompt(new FakeStore(Card(1)))).IsNull();
        AssertThat(HandClickRules.TrashPrompt(null)).IsNull();
    }

    [TestCase]
    public static void OnlyAnEmptyHandThatWouldTakeThePilePicksItUpWhole()
    {
        AssertBool(HandClickRules.TakesWholePile(0, true)).IsTrue();
        AssertBool(HandClickRules.TakesWholePile(1, true)).IsFalse();
        AssertBool(HandClickRules.TakesWholePile(0, false)).IsFalse();
    }

    // A store over a list, last in first out, that accepts everything.
    private class FakeStore(params StoredItem[] items) : IItemStore
    {
        private readonly List<StoredItem> _items = items.ToList();

        public int Count => _items.Count;
        public StoredItem? Peek() => _items.Count == 0 ? null : _items[^1];
        public bool CanPut(StoredItem item) => true;

        public bool Put(StoredItem item)
        {
            _items.Add(item);
            return true;
        }

        public StoredItem? TakeLast()
        {
            var last = Peek();
            if (last != null)
                _items.RemoveAt(_items.Count - 1);
            return last;
        }
    }

    // A held open box: the one store that picks what it gives up.
    private sealed class FakeBox : FakeStore, IPickingStore
    {
        public StoredItem? PeekLast(Func<StoredItem, bool> accepts) => null;
        public StoredItem? TakeLast(Func<StoredItem, bool> accepts) => null;
    }
}
