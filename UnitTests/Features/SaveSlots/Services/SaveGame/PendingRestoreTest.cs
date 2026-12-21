using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;
using Saveable;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class PendingRestoreTest
{
    [TestCase]
    public static void ASaveWithoutACardListLeavesTheSceneCardsAlone()
    {
        var pending = PendingRestores.Create();

        AssertBool(pending.ExpectCards(new NodeSave(), canSpawn: true)).IsFalse();
        AssertBool(pending.CanRecreate(canSpawn: true)).IsFalse();
    }

    [TestCase]
    public static void NothingToSpawnWithLeavesTheSceneCardsAlone()
    {
        var pending = PendingRestores.Create();

        AssertBool(pending.ExpectCards(SaveWithCards(Entry(0f)), canSpawn: false)).IsFalse();
        AssertBool(pending.CanRecreate(canSpawn: false)).IsFalse();
    }

    [TestCase]
    public static void EachSavedCardEntryIsRespawnedInOrder()
    {
        var pending = PendingRestores.Create();
        AssertBool(pending.ExpectCards(SaveWithCards(Entry(1f), Entry(2f), Entry(3f)), canSpawn: true)).IsTrue();
        AssertBool(pending.CanRecreate(canSpawn: true)).IsTrue();
        var xs = new List<float>();

        var count = pending.RecreateCards(card => xs.Add(card.Position.X));

        AssertThat(count).IsEqual(3);
        AssertThat(xs).ContainsExactly(1f, 2f, 3f);
        AssertBool(pending.CanRecreate(canSpawn: true)).IsFalse();
    }

    [TestCase]
    public static void AnUnreadableEntryIsSkippedAndTheOtherCardsComeBack()
    {
        var pending = PendingRestores.Create();
        var unreadable = new Dictionary<string, object> { ["position"] = Vector3.Zero };
        pending.ExpectCards(SaveWithCards(Entry(1f), unreadable, Entry(3f)), canSpawn: true);
        var xs = new List<float>();

        var count = pending.RecreateCards(card => xs.Add(card.Position.X));

        AssertThat(count).IsEqual(2);
        AssertThat(xs).ContainsExactly(1f, 3f);
    }

    [TestCase]
    public static void ACardThatFailsToRespawnCostsOnlyItself()
    {
        var pending = PendingRestores.Create();
        pending.ExpectCards(SaveWithCards(Entry(1f), Entry(2f)), canSpawn: true);
        var seen = 0;

        var count = pending.RecreateCards(_ =>
        {
            if (seen++ == 0)
                throw new InvalidOperationException("no spawner");
        });

        AssertThat(count).IsEqual(1);
    }

    [TestCase]
    public static void TheHandIsHeldUntilItIsTakenAndThenForgotten()
    {
        var pending = PendingRestores.Create();
        var hand = new HandRecords.Saved(-1, []);

        AssertObject(pending.TakeHand()).IsNull();
        pending.ExpectHand(hand);

        AssertObject(pending.TakeHand()).IsSame(hand);
        AssertObject(pending.TakeHand()).IsNull();
    }

    private static NodeSave SaveWithCards(params object[] entries)
    {
        var save = new NodeSave();
        save.SetOrAddProperty("cards", new List<object>(entries));
        return save;
    }

    private static Dictionary<string, object> Entry(float x) => new()
    {
        ["position"] = new Vector3(x, 0f, 0f),
        ["rotation"] = Vector3.Zero,
        ["parentPath"] = ""
    };
}
