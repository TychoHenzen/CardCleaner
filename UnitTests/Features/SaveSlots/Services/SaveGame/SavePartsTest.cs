using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;
using Saveable;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class SavePartsTest
{
    [TestCase]
    public static void EveryPartIsPutUnderItsOwnKey()
    {
        var save = new NodeSave();

        SaveParts.PutCards(save, []);
        SaveParts.PutContainers(save, []);
        SaveParts.PutBundles(save, []);
        SaveParts.PutHand(save, new Dictionary<string, object> { ["Front"] = -1 }, 0);

        AssertThat(save.Properties.Keys).Contains("cards", "containers", "bundles", "hand");
    }

    [TestCase]
    public static void ASaveWithNoPartsReadsAsNoPartsAtAll()
    {
        var read = SaveParts.ReadAll(new NodeSave());

        AssertObject(read.Containers).IsNull();
        AssertObject(read.Bundles).IsNull();
        AssertObject(read.Hand).IsNull();
    }

    [TestCase]
    public static void AKeyThatHoldsNullReadsAsAnEmptyListButNoHand()
    {
        var save = new NodeSave();
        save.SetOrAddProperty<object?>("containers", null);
        save.SetOrAddProperty<object?>("bundles", null);
        save.SetOrAddProperty<object?>("hand", null);

        var read = SaveParts.ReadAll(save);

        AssertThat(read.Containers).IsEmpty();
        AssertThat(read.Bundles).IsEmpty();
        AssertObject(read.Hand).IsNull();
    }

    [TestCase]
    public static void AMalformedContainerStopsTheReadBeforeAnythingIsReturned()
    {
        var save = new NodeSave();
        save.SetOrAddProperty("containers", new List<object>
        {
            new Dictionary<string, object> { ["ScenePath"] = "res://a.tscn", ["Kind"] = "NotAKind" },
        });

        AssertThrown(() => SaveParts.ReadAll(save)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void AMalformedBundleOrHandStopsTheRead()
    {
        var bundle = new NodeSave();
        bundle.SetOrAddProperty("bundles",
            new List<object> { new Dictionary<string, object> { ["Kind"] = "NotAKind" } });
        var hand = new NodeSave();
        hand.SetOrAddProperty("hand", new Dictionary<string, object> { ["Front"] = 5, ["Items"] = new List<object>() });

        AssertThrown(() => SaveParts.ReadAll(bundle)).IsInstanceOf<FormatException>();
        AssertThrown(() => SaveParts.ReadAll(hand)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void APutPartReadsBackAsWritten()
    {
        var save = new NodeSave();
        SaveParts.PutContainers(save, [ContainerRecords.RecordOf(new ContainerRecords.Saved("res://a.tscn",
            CardCleaner.Scripts.Features.Packs.Models.CardContainerKind.Booster, 5UL, Vector3.One, Vector3.Zero))]);
        SaveParts.PutHand(save, HandRecords.RecordOf(-1, []), 0);

        var read = SaveParts.ReadAll(save);

        AssertThat(read.Containers!.Count).IsEqual(1);
        AssertThat(read.Containers[0].Seed).IsEqual(5UL);
        AssertThat(read.Hand!.Items).IsEmpty();
    }
}
