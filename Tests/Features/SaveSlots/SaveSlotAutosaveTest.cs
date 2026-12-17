using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Features.SaveSlots;

/// <summary>
/// The autosave timer writes the active slot and no other slot, and never a slot whose save did not load. The service
/// runs against an in-memory slot file system.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class SaveSlotAutosaveTest
{
    private const float ShortInterval = 0.05f;

    [TestCase]
    public static async Task AutosaveWritesOnlyTheActiveSlot()
    {
        using var scene = new SaveWorld("SlotAutosaveWorld");
        var files = new InMemorySlotFileSystem();
        var service = Start(scene, files, autoLoad: false);

        await NextAutosave(service);

        AssertBool(files.Exists(SaveSlotLayout.FileFor(SlotName("a")))).IsTrue();
        AssertThat(new SlotStore(files).List().Count).IsEqual(1);
        AssertBool(files.Exists(SaveSlotLayout.FileFor(SlotName("b")))).IsFalse();
    }

    [TestCase]
    public static async Task AutosaveStartsAFreshSlotAfterItsLoadFoundNoFile()
    {
        using var scene = new SaveWorld("SlotAutosaveFreshWorld");
        var files = new InMemorySlotFileSystem();
        var service = Start(scene, files, autoLoad: true);

        await NextAutosave(service);

        AssertBool(files.Exists(SaveSlotLayout.FileFor(SlotName("a")))).IsTrue();
    }

    [TestCase]
    public static async Task AutosaveLeavesARefusedSaveAsItWas() =>
        await AssertTheSaveIsLeftAsItWas("SlotAutosaveRefusedWorld", "{\"Version\":2,\"Payload\":\"{}\"}");

    // The save is readable, but its one container record is malformed, so the load throws part way.
    [TestCase]
    public static async Task AutosaveLeavesASaveWhoseLoadThrewAsItWas()
    {
        var record = new NodeSave();
        record.SetOrAddProperty("containers",
            new List<object> { new Dictionary<string, object> { ["Kind"] = "NotAKind" } });
        var tree = new TreeSave();
        tree.SetOrAddCollection("game_save_service", record);
        var saveText = SaveEnvelope.Write(SaveExtension.SerializeObject(tree), DateTime.UtcNow);

        await AssertTheSaveIsLeftAsItWas("SlotAutosaveThrewWorld", saveText);
    }

    [TestCase]
    public static void ASlotIsSavedAgainOnceItLoads()
    {
        using var scene = new SaveWorld("SlotSavedAgainWorld");
        var files = new InMemorySlotFileSystem();
        var file = SaveSlotLayout.FileFor(SlotName("a"));
        files.Seed(file, "not a save");
        var service = Start(scene, files, autoLoad: false);
        service.LoadGame();
        AssertBool(service.ManualSave()).IsFalse();

        files.Seed(file, SaveEnvelope.Write(SaveSystem.SerializeTree(scene.World), DateTime.UtcNow));
        service.LoadGame();

        AssertBool(service.ManualSave()).IsTrue();
    }

    private static async Task AssertTheSaveIsLeftAsItWas(string worldName, string saveText)
    {
        using var scene = new SaveWorld(worldName);
        var files = new InMemorySlotFileSystem();
        var file = SaveSlotLayout.FileFor(SlotName("a"));
        files.Seed(file, saveText);
        var service = Start(scene, files, autoLoad: true);

        await NextAutosave(service);

        AssertBool(service.ManualSave()).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(file)).IsEqual(saveText);
    }

    // A service on slot "a" in a world that is the current scene, with a short autosave interval.
    private static GameSaveService Start(SaveWorld scene, InMemorySlotFileSystem files, bool autoLoad)
    {
        var service = scene.Add(new GameSaveService(files, SaveWorld.SlotNamed("a"))
        {
            AutoLoadOnStart = autoLoad,
            AutoSaveInterval = ShortInterval,
        });
        AddNode(scene.World, autoFree: false);
        scene.Enter();
        return service;
    }

    // The timer's Timeout handler (SaveGame) was connected in _Ready, before this await, so it runs first. A deferred
    // load runs before any timer does. The awaiter's continuation runs inside the timer's emission, so the wait of one
    // frame hands the rest of the test, and the end-of-test SaveWorld.Dispose that frees the timer's service, to a
    // point after the emission has returned: Godot prints an error for an object freed while it emits a signal.
    private static async Task NextAutosave(GameSaveService service)
    {
        var timer = service.GetChildren().OfType<Timer>().Single();
        await service.ToSignal(timer, Timer.SignalName.Timeout);
        await BoundedWait.ProcessFrames(1);
    }

    private static SaveSlotName SlotName(string raw)
    {
        if (!SaveSlotName.TryCreate(raw, out var name, out var reason))
            throw new InvalidOperationException(reason);

        return name;
    }
}
