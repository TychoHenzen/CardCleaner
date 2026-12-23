using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities;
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
        var service = Start(scene, files);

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
        var service = StartLoadingOnReady(scene, files);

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
        var saveText = SaveEnvelope.Write(SaveWithAnUnknownKind(), DateTime.UtcNow);

        await AssertTheSaveIsLeftAsItWas("SlotAutosaveThrewWorld", saveText);
    }

    // The throw names its kind and its code lines on the failed-load line (#760).
    [TestCase]
    public static void AFailedLoadLogsTheExceptionsKindAndStack()
    {
        using var scene = new SaveWorld("SlotFailedLoadLogWorld");
        var files = new InMemorySlotFileSystem();
        files.Seed(SaveSlotLayout.FileFor(SlotName("a")), SaveEnvelope.Write(SaveWithAnUnknownKind(), DateTime.UtcNow));
        var service = Start(scene, files);
        var sink = new RecordingLog();
        ILog.Sink = sink;

        service.LoadGame();

        var line = sink.Errors.Single(error => error.StartsWith("Failed to load game", StringComparison.Ordinal));
        AssertBool(line.Contains("FormatException", StringComparison.Ordinal)).IsTrue();
        AssertBool(line.Contains("unknown kind 'NotAKind'", StringComparison.Ordinal)).IsTrue();
        AssertBool(line.Contains(" at ", StringComparison.Ordinal)).IsTrue();
    }

    // The game's load is put off until the shop is the current scene, but a test can ask with none (#760).
    [TestCase]
    public static void ALoadWithNoCurrentSceneLogsOneLineAndTheSlotIsNotSaved()
    {
        using var scene = new SaveWorld("SlotNoSceneWorld");
        var files = new InMemorySlotFileSystem();
        var file = SaveSlotLayout.FileFor(SlotName("a"));
        var saveText = SaveEnvelope.Write("{}", DateTime.UtcNow);
        files.Seed(file, saveText);
        var service = Start(scene, files);
        scene.Tree.CurrentScene = null;
        var sink = new RecordingLog();
        ILog.Sink = sink;

        service.LoadGame();

        AssertThat(sink.Errors.Count).IsEqual(1);
        AssertBool(sink.Errors[0].Contains("no scene is loaded", StringComparison.Ordinal)).IsTrue();
        AssertBool(sink.Errors[0].Contains("NullReference", StringComparison.Ordinal)).IsFalse();
        AssertBool(service.ManualSave()).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(file)).IsEqual(saveText);
    }

    private static string SaveWithAnUnknownKind() => SaveExtension.SerializeObject(UnknownKindTree());

    private static TreeSave UnknownKindTree()
    {
        var record = new NodeSave();
        record.SetOrAddProperty("containers",
            new List<object> { new Dictionary<string, object> { ["Kind"] = "NotAKind" } });
        var tree = new TreeSave();
        tree.SetOrAddCollection("game_save_service", record);
        return tree;
    }

    [TestCase]
    public static void ASlotIsSavedAgainOnceItLoads()
    {
        using var scene = new SaveWorld("SlotSavedAgainWorld");
        var files = new InMemorySlotFileSystem();
        var file = SaveSlotLayout.FileFor(SlotName("a"));
        files.Seed(file, "not a save");
        var service = Start(scene, files);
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
        var service = StartLoadingOnReady(scene, files);

        await NextAutosave(service);

        AssertBool(service.ManualSave()).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(file)).IsEqual(saveText);
    }

    // A service on slot "a" in a world that is the current scene, with a short autosave interval. It loads only when
    // the test asks.
    private static GameSaveService Start(SaveWorld scene, InMemorySlotFileSystem files) =>
        Enter(scene, new GameSaveService(files, SaveWorld.SlotNamed("a")) { AutoLoadOnStart = false });

    // The same service, loading the slot as it becomes ready (a deferred load).
    private static GameSaveService StartLoadingOnReady(SaveWorld scene, InMemorySlotFileSystem files) =>
        Enter(scene, new GameSaveService(files, SaveWorld.SlotNamed("a")) { AutoLoadOnStart = true });

    private static GameSaveService Enter(SaveWorld scene, GameSaveService created)
    {
        created.AutoSaveInterval = ShortInterval;
        var service = scene.Add(created);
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
