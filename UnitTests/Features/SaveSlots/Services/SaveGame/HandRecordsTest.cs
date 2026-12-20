using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class HandRecordsTest
{
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private static readonly float[] Elements = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];

    [TestCase]
    public static void ACardABoosterAndAPileReadBackInHandOrderWithTheFront()
    {
        var card = new StoredCard(new CardSignature(Elements), 3, 6);
        var booster = new ContainerRecords.Saved(BoosterScene, CardContainerKind.Booster, 42UL, new Vector3(1f, 2f, 3f),
            Vector3.Zero);
        var pile = new HandRecords.SavedPile([new StoredCard(null, 1, null), new StoredCard(null, 2, 5)], 9);
        var written = HandRecords.RecordOf(1, [HandRecords.CardItem(card), HandRecords.ContainerItem(booster),
            HandRecords.PileItem(pile)]);

        var read = HandRecords.Parse(written);

        AssertThat(read.Front).IsEqual(1);
        AssertThat(read.Items.Count).IsEqual(3);
        AssertThat(read.Items[0]).IsEqual(card);
        AssertThat(((ContainerRecords.Saved)read.Items[1]).Seed).IsEqual(42UL);
        AssertThat(((ContainerRecords.Saved)read.Items[1]).Position).IsEqual(new Vector3(1f, 2f, 3f));
        var readPile = (HandRecords.SavedPile)read.Items[2];
        AssertThat(Keys(readPile.Cards)).IsEqual(Keys(pile.Cards));
        AssertThat(readPile.Seed).IsEqual(9);
    }

    [TestCase]
    public static void AnEmptyHandReadsBackEmptyWithNoFront()
    {
        var read = HandRecords.Parse(HandRecords.RecordOf(-1, []));

        AssertThat(read.Items).IsEmpty();
        AssertThat(read.Front).IsEqual(-1);
    }

    // Each broken hand record fails the parse: a front that is not one of the items, an item that is not exactly one
    // card, one container or one pile, a card that cannot be read, and a carried pile without cards.
    [TestCase("front past the items")]
    [TestCase("front on an empty hand")]
    [TestCase("empty item")]
    [TestCase("card and container")]
    [TestCase("card and pile")]
    [TestCase("short signature")]
    [TestCase("pile without cards")]
    public static void AMalformedHandRecordFailsTheParse(string fault)
    {
        var card = new Dictionary<string, object> { ["Type"] = "card", ["LookSeed"] = 1 };
        var container = new Dictionary<string, object>
        {
            ["ScenePath"] = BoosterScene, ["Kind"] = "Booster", ["Position"] = Vector3.Zero,
            ["Rotation"] = Vector3.Zero,
        };
        var (front, item) = fault switch
        {
            "front past the items" => (1, new Dictionary<string, object> { ["Card"] = card }),
            "front on an empty hand" => (0, null),
            "empty item" => (0, new Dictionary<string, object>()),
            "card and container" => (0, new Dictionary<string, object> { ["Card"] = card, ["Container"] = container }),
            "card and pile" => (0, new Dictionary<string, object> { ["Card"] = card, ["Pile"] = Pile(card) }),
            "short signature" => (0, new Dictionary<string, object>
            {
                ["Card"] = new Dictionary<string, object> { ["Type"] = "card", ["Signature"] = new[] { 0.5f, 0.5f } },
            }),
            "pile without cards" => (0, new Dictionary<string, object> { ["Pile"] = Pile() }),
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Unknown fault")
        };
        var raw = new Dictionary<string, object>
        {
            ["Front"] = front,
            ["Items"] = item == null ? new List<object>() : new List<object> { item },
        };

        AssertThrown(() => HandRecords.Parse(raw)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void AContainerItemWithAMalformedRecordFailsTheParse()
    {
        var raw = new Dictionary<string, object>
        {
            ["Front"] = 0,
            ["Items"] = new List<object>
            {
                new Dictionary<string, object>
                {
                    ["Container"] = new Dictionary<string, object> { ["ScenePath"] = BoosterScene, ["Kind"] = "Nope" }
                }
            },
        };

        AssertThat(FailureOf(() => HandRecords.Parse(raw))).Contains("unknown kind");
    }

    private static Dictionary<string, object> Pile(params object[] cards) =>
        new() { ["Cards"] = cards.ToList(), ["Seed"] = 7 };

    private static string FailureOf(Action parse)
    {
        try
        {
            parse();
        }
        catch (FormatException ex)
        {
            return ex.Message;
        }

        throw new InvalidOperationException("The parse did not fail");
    }

    // A stored card compared by what it holds, since its signature carries an array.
    private static string Keys(IEnumerable<StoredCard> cards) => string.Join(";",
        cards.Select(card => $"{string.Join(",", card.Signature?.Elements ?? [])}|{card.LookSeed}|{card.Price}"));
}
