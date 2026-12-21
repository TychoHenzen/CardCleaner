using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class BundleRecordsTest
{
    private static readonly float[] Elements = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];

    [TestCase]
    public static void ADeckAndAPileReadBackWithTheirPosesSeedsAndCardsInOrder()
    {
        var deckCards = new[] { new StoredCard(new CardSignature(Elements), 1, 4), new StoredCard(null, 2, null) };
        var pileCards = new[] { new StoredCard(null, 3, 8), new StoredCard(null, 4, null), new StoredCard(null, 5, 2) };
        var written = new List<object>
        {
            BundleRecords.RecordOf(new BundleRecords.Saved(CardBundleKind.Deck, new Vector3(1f, 0f, 2f),
                new Vector3(0f, 0.5f, 0f), deckCards, null)),
            BundleRecords.RecordOf(new BundleRecords.Saved(CardBundleKind.Pile, new Vector3(-3f, 1f, 0f),
                Vector3.Zero, pileCards, 77))
        };

        var read = BundleRecords.Parse(written);

        AssertThat(read.Select(bundle => bundle.Kind)).ContainsExactly(CardBundleKind.Deck, CardBundleKind.Pile);
        AssertThat(read[0].Position).IsEqual(new Vector3(1f, 0f, 2f));
        AssertThat(read[0].Rotation).IsEqual(new Vector3(0f, 0.5f, 0f));
        AssertThat(Keys(read[0].Cards)).IsEqual(Keys(deckCards));
        AssertObject(read[0].Seed).IsNull();
        AssertThat(read[1].Position).IsEqual(new Vector3(-3f, 1f, 0f));
        AssertThat(Keys(read[1].Cards)).IsEqual(Keys(pileCards));
        AssertThat(read[1].Seed).IsEqual(77);
    }

    [TestCase("Heap", "card")]
    [TestCase("Pile", "none")]
    [TestCase("Deck", "container")]
    [TestCase("Deck", "short signature")]
    public static void AMalformedDeckOrPileRecordFailsTheParse(string kind, string item)
    {
        var cards = item switch
        {
            "none" => new List<object>(),
            "container" => [Item("container", scenePath: "res://Scenes/Shop/Items/Booster.tscn", kind: "Booster")],
            "short signature" => [Item("card", signature: [0.5f, 0.5f])],
            _ => [Item("card")]
        };
        var raw = new List<object>
        {
            new Dictionary<string, object>
            {
                ["Kind"] = kind,
                ["Position"] = new Vector3(1f, 0f, 2f),
                ["Rotation"] = Vector3.Zero,
                ["Cards"] = cards,
            },
        };

        AssertThrown(() => BundleRecords.Parse(raw)).IsInstanceOf<FormatException>();
    }

    [TestCase("Position")]
    [TestCase("Rotation")]
    public static void ABundleWithoutAPoseFailsTheParse(string missing)
    {
        var record = new Dictionary<string, object>
        {
            ["Kind"] = "Pile",
            ["Position"] = Vector3.Zero,
            ["Rotation"] = Vector3.Zero,
            ["Cards"] = new List<object> { Item("card") },
        };
        record.Remove(missing);

        AssertThat(FailureOf(() => BundleRecords.Parse([record]))).Contains(missing.ToLowerInvariant());
    }

    [TestCase]
    public static void ARecordWrittenBeforePilesKeptASeedReadsWithNone()
    {
        var record = new Dictionary<string, object>
        {
            ["Kind"] = "Pile",
            ["Position"] = Vector3.Zero,
            ["Rotation"] = Vector3.Zero,
            ["Cards"] = new List<object> { Item("card") },
        };

        AssertObject(BundleRecords.Parse([record]).Single().Seed).IsNull();
    }

    private static Dictionary<string, object?> Item(string type, string? scenePath = null, string? kind = null,
        float[]? signature = null) => new()
    {
        ["Type"] = type,
        ["ScenePath"] = scenePath,
        ["Kind"] = kind,
        ["Signature"] = signature,
        ["LookSeed"] = 1,
    };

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
