using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class ContainerRecordsTest
{
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private static readonly float[] Elements = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];

    [TestCase]
    public static void AShutBoxWithItsContentsReadsBackAsItWasWritten()
    {
        var contents = new StoredItem[]
        {
            new StoredCard(new CardSignature(Elements), 11, 5),
            new StoredContainer("res://Scenes/Shop/Items/Booster.tscn", CardContainerKind.Booster, ulong.MaxValue, 9),
            new StoredCard(null, null, null)
        };
        var written = new ContainerRecords.Saved(BoxScene, CardContainerKind.Box, 12345UL, new Vector3(1f, 0f, 2f),
            new Vector3(0f, 1.5f, 0f), false, 7, contents);

        var read = Parse(written);

        AssertThat(read.ScenePath).IsEqual(BoxScene);
        AssertThat(read.Kind).IsEqual(CardContainerKind.Box);
        AssertThat(read.Seed).IsEqual(12345UL);
        AssertThat(read.Position).IsEqual(new Vector3(1f, 0f, 2f));
        AssertThat(read.Rotation).IsEqual(new Vector3(0f, 1.5f, 0f));
        AssertBool(read.LidOpen).IsFalse();
        AssertThat(read.Price).IsEqual(7);
        AssertThat(read.Contents!.Count).IsEqual(3);
        AssertThat(read.Contents.OfType<StoredCard>().First().Signature!.Value.Elements).IsEqual(Elements);
        AssertThat(read.Contents[1]).IsEqual(contents[1]);
    }

    [TestCase]
    public static void AFreshBoxKeepsNoContentsListAndAnOpenLidStaysOpen()
    {
        var read = Parse(new ContainerRecords.Saved(BoxScene, CardContainerKind.Box, null, Vector3.Zero,
            Vector3.Zero, true));

        AssertObject(read.Contents).IsNull();
        AssertObject(read.Seed).IsNull();
        AssertObject(read.Price).IsNull();
        AssertBool(read.LidOpen).IsTrue();
    }

    [TestCase]
    public static void ASeedPastTheSignedRangeSurvivesTheRecord()
    {
        var read = Parse(new ContainerRecords.Saved(BoxScene, CardContainerKind.Pack, ulong.MaxValue, Vector3.Zero,
            Vector3.Zero));

        AssertThat(read.Seed).IsEqual(ulong.MaxValue);
    }

    // Only a cardboard box holds stored items, and each one must be readable: a card with an eight-value signature,
    // or a booster or booster box with a scene.
    [TestCase("Pack", "card")]
    [TestCase("Box", "coin")]
    [TestCase("Box", "nested box")]
    [TestCase("Box", "short signature")]
    [TestCase("Box", "container without a scene")]
    public static void AContainerRecordWithUnreadableContentsIsMalformed(string kind, string item)
    {
        var raw = Record(("Kind", kind), ("Contents", new List<object> { StoredItemRecord(item) }));

        AssertThrown(() => ContainerRecords.Parse(raw)).IsInstanceOf<FormatException>();
    }

    [TestCase("NotAKind", null, "unknown kind")]
    [TestCase("Box", "-4", "unreadable seed")]
    [TestCase("Box", "abc", "unreadable seed")]
    public static void AnUnknownKindOrAnUnreadableSeedIsMalformed(string kind, string? seed, string fault)
    {
        var raw = Record(("Kind", kind), ("Seed", seed));

        AssertThat(FailureOf(() => ContainerRecords.Parse(raw))).Contains(fault);
    }

    [TestCase("Position")]
    [TestCase("Rotation")]
    public static void AContainerWithoutAPoseIsMalformed(string missing)
    {
        var raw = Record(("Kind", "Box"), (missing, null));

        AssertThat(FailureOf(() => ContainerRecords.Parse(raw))).Contains(missing.ToLowerInvariant());
    }

    [TestCase]
    public static void ABadPriceIsDroppedAndTheContainerStillReads()
    {
        var raw = Record(("Kind", "Booster"), ("Price", -3L));

        var read = ContainerRecords.Parse(raw).Single();

        AssertObject(read.Price).IsNull();
    }

    [TestCase]
    public static void AnEmptyListReadsAsNoContainers() =>
        AssertThat(ContainerRecords.Parse(new List<object>())).IsEmpty();

    private static ContainerRecords.Saved Parse(ContainerRecords.Saved written) =>
        ContainerRecords.Parse(new List<object> { ContainerRecords.RecordOf(written) }).Single();

    // One container record with a pose, and the given fields set over it; a null value leaves the field out.
    private static List<object> Record(params (string Key, object? Value)[] fields)
    {
        var record = new Dictionary<string, object>
        {
            ["ScenePath"] = BoxScene,
            ["Position"] = new Vector3(1f, 0f, 2f),
            ["Rotation"] = Vector3.Zero
        };
        foreach (var (key, value) in fields)
        {
            if (value == null)
                record.Remove(key);
            else
                record[key] = value;
        }

        return [record];
    }

    private static Dictionary<string, object> StoredItemRecord(string item) => item switch
    {
        "card" => new Dictionary<string, object> { ["Type"] = "card", ["LookSeed"] = 1 },
        "coin" => new Dictionary<string, object> { ["Type"] = "coin" },
        "nested box" => new Dictionary<string, object>
            { ["Type"] = "container", ["ScenePath"] = BoxScene, ["Kind"] = "Box" },
        "short signature" => new Dictionary<string, object>
            { ["Type"] = "card", ["Signature"] = new[] { 0.5f, 0.5f } },
        "container without a scene" => new Dictionary<string, object> { ["Type"] = "container", ["Kind"] = "Booster" },
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Unknown test item")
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
}
