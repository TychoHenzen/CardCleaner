using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Packs.Models;
using Saveable.Extensions;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The slot record of the player's hand, as plain data: every item in hand order with the front item marked. A
///     card is written as a stored card (signature, look seed, price); a container as a whole container record, so a
///     cardboard box keeps its flaps and what it holds; a carried pile as its cards in the order they went in and its
///     seed. <see cref="SavedHand" /> writes it from the hand's bodies and puts it back.
/// </summary>
internal static class HandRecords
{
    private const string Holder = "The hand";

    /// <summary>
    ///     The hand read back from a slot: each item a <see cref="StoredCard" />, a
    ///     <see cref="ContainerRecords.Saved" /> or a <see cref="SavedPile" />.
    /// </summary>
    internal sealed record Saved(int Front, IReadOnlyList<object> Items);

    /// <summary>
    ///     A carried pile read back from a slot: its cards, first in first, and the seed it lays them by.
    /// </summary>
    internal sealed record SavedPile(IReadOnlyList<StoredCard> Cards, int? Seed);

    private sealed class HandRecord
    {
        public int Front { get; set; } = -1;
        public List<ItemRecord> Items { get; set; } = new();
    }

    // Exactly one of the three is set.
    private sealed class ItemRecord
    {
        public SavedStoredItems.Record? Card { get; set; }
        public object? Container { get; set; }
        public PileRecord? Pile { get; set; }
    }

    private sealed class PileRecord
    {
        public List<SavedStoredItems.Record>? Cards { get; set; }
        public int? Seed { get; set; }
    }

    /// <summary>The record to write for the held items, in hand order, with the front item's index.</summary>
    /// <remarks>An item is a <see cref="StoredCard" />, a <see cref="ContainerRecords.Saved" /> or a pile.</remarks>
    internal static object RecordOf(int front, IEnumerable<object> items) => new HandRecord
    {
        Front = front,
        Items = items.Select(ItemOf).ToList()
    };

    internal static object CardItem(StoredItem card) => new ItemRecord { Card = SavedStoredItems.RecordOf(card) };

    internal static object ContainerItem(ContainerRecords.Saved container) =>
        new ItemRecord { Container = ContainerRecords.RecordOf(container) };

    internal static object PileItem(SavedPile pile) => new ItemRecord
    {
        Pile = new PileRecord
        {
            Cards = pile.Cards.Select(card => SavedStoredItems.RecordOf(card)).ToList(),
            Seed = pile.Seed
        }
    };

    private static ItemRecord ItemOf(object item) => (ItemRecord)item;

    /// <summary>
    ///     Checks the hand record of a slot and returns it. Throws <see cref="FormatException" /> when an item cannot
    ///     be read or the front is not one of the items, so a caller that parses first keeps the scene intact.
    /// </summary>
    internal static Saved Parse(object raw)
    {
        var record = SaveExtension.DeserializeObject<HandRecord>(SaveExtension.SerializeObject(raw))
                     ?? throw new FormatException($"{Holder} record cannot be read");
        var items = record.Items.Select(ParseItem).ToList();
        if (items.Count == 0 ? record.Front != -1 : record.Front < 0 || record.Front >= items.Count)
            throw new FormatException($"{Holder} has front item {record.Front} of {items.Count}");

        return new Saved(record.Front, items);
    }

    private static object ParseItem(ItemRecord item) => item switch
    {
        { Card: { } card, Container: null, Pile: null } => SavedStoredItems.ParseCard(card, Holder),
        { Card: null, Container: { } container, Pile: null } =>
            ContainerRecords.Parse(new List<object> { container })[0],
        { Card: null, Container: null, Pile: { } pile } => ParsePile(pile),
        _ => throw new FormatException($"{Holder} holds an item that is not one card, one container or one pile")
    };

    private static SavedPile ParsePile(PileRecord pile) =>
        pile.Cards is { Count: > 0 } cards
            ? new SavedPile(cards.Select(card => SavedStoredItems.ParseCard(card, $"{Holder}'s pile")).ToList(),
                pile.Seed)
            : throw new FormatException($"{Holder} carries a pile that holds no cards");
}
