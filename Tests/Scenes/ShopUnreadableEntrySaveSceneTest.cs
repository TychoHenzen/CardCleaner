using System;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities;
using Godot;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The bought lots, the hired staff, the shop XP and the shop day with its debt through the real save path of the
///     shop. A slot whose entry for one of them is there but cannot be read fails to load, so the next autosave does
///     not write a fresh shop over it (the slot file keeps the same bytes), as an unreadable furniture list does. The
///     day and the debt are written together, so a slot with only one of them is damaged too. A slot with no entry at
///     all is an older save, which loads as a fresh shop and is written again.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopUnreadableEntrySaveSceneTest
{
    private const string SlotName = "expansion";
    private const string Lots = "expansions";
    private const string LotsKey = "owned";
    private const string Staff = "staff";
    private const string StaffKey = "hired";
    private const string Xp = "shop_progression";
    private const string XpKey = "xp";
    private const string Day = "shop_day";
    private const string DayKey = "day";
    private const string DebtKey = "debt";
    private const double ShortAutosaveSeconds = 0.05;

    private InMemorySlotFileSystem _files = null!;
    private ShopExpansionRig _rig = null!;
    private string _slotFile = null!;
    private ILog? _previousSink;

    [BeforeTest]
    public async Task Setup()
    {
        _previousSink = ILog.Sink;
        _files = new InMemorySlotFileSystem();
        _rig = await ShopExpansionRig.StartAsync(_files);
        if (!SaveSlotName.TryCreate(SlotName, out var slot, out var reason))
            throw new InvalidOperationException(reason);
        _slotFile = SaveSlotLayout.FileFor(slot);
    }

    [AfterTest]
    public void Teardown()
    {
        ILog.Sink = _previousSink;
        _rig.Close();
        ShopPauseRig.Teardown();
    }

    [TestCase]
    public async Task AnUnreadableListOfBoughtLotsSurvivesTheNextAutosave()
    {
        var damaged = SaveWithEntry(Lots, LotsKey, "not a list");
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Expansion save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task AnUnreadableListOfHiredStaffSurvivesTheNextAutosave()
    {
        var damaged = SaveWithEntry(Staff, StaffKey, "not a list");
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Staff save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task AnUnreadableShopXpSurvivesTheNextAutosave()
    {
        var damaged = SaveWithEntry(Xp, XpKey, "twelve");
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Shop XP save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task AnUnreadableShopDaySurvivesTheNextAutosave()
    {
        var damaged = SaveWithDay("two", 40L);
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Shop day save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task AnUnreadableShopDebtSurvivesTheNextAutosave()
    {
        var damaged = SaveWithDay(5L, "many");
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Shop day save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task ADayWithNoDebtEntrySurvivesTheNextAutosave()
    {
        var damaged = SaveWithDay(5L, null);
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Shop day save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task ADebtTooLargeForTheGameSurvivesTheNextAutosave()
    {
        var damaged = SaveWithDay(5L, 3_000_000_000L);
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
        AssertBool(log.Errors.Any(error => error.Contains("Shop day save is unreadable"))).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsFalse();
    }

    [TestCase]
    public async Task ASavedDayBelowOneAndDebtBelowZeroLoadClampedAndTheNextAutosaveWritesThem()
    {
        var clamped = SaveWithDay(-5L, -3L);
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertBool(log.Errors.Any(error => error.Contains("is unreadable"))).IsFalse();
        AssertInt(_rig.Day.Day).IsEqual(1);
        AssertInt(_rig.Day.Debt).IsEqual(0);
        AssertBool(_files.Peek(_slotFile) != clamped).IsTrue();
        var written = ReadTree().Collections[Day];
        AssertInt((int)written.GetProperty<long>(DayKey)).IsEqual(1);
        AssertInt((int)written.GetProperty<long>(DebtKey)).IsEqual(0);
        AssertBool(_rig.Saves.ManualSave()).IsTrue();
    }

    [TestCase]
    public async Task AnOlderSaveWithNoEntriesLoadsAFreshShopAndTheNextAutosaveWritesIt()
    {
        var older = SaveWithoutEntries();
        var log = new RecordingLog();
        ILog.Sink = log;

        _rig.Saves.LoadGame();
        await NextAutosave();

        AssertBool(log.Errors.Any(error => error.Contains("is unreadable"))).IsFalse();
        AssertInt(_rig.Progression.Xp).IsEqual(0);
        AssertBool(_rig.Expansion.Plan.Owned.Count == 0).IsTrue();
        AssertBool(_rig.Staff.HiredRoles.Count == 0).IsTrue();
        AssertBool(_files.Peek(_slotFile) != older).IsTrue();
        var written = ReadTree();
        AssertBool(written.Collections[Lots].Properties.ContainsKey(LotsKey)).IsTrue();
        AssertBool(written.Collections[Staff].Properties.ContainsKey(StaffKey)).IsTrue();
        AssertBool(written.Collections[Xp].Properties.ContainsKey(XpKey)).IsTrue();
        AssertInt(_rig.Day.Day).IsEqual(1);
        AssertInt(_rig.Day.Debt).IsEqual(0);
        AssertBool(written.Collections[Day].Properties.ContainsKey(DayKey)).IsTrue();
        AssertBool(written.Collections[Day].Properties.ContainsKey(DebtKey)).IsTrue();
        AssertBool(_rig.Saves.ManualSave()).IsTrue();
    }

    /// <summary>
    ///     Writes a slot of the shop as it stands, then replaces one saved entry with <paramref name="value" />.
    ///     Returns the slot file's new text.
    /// </summary>
    private string SaveWithEntry(string collection, string key, string value)
    {
        AssertBool(_rig.Saves.ManualSave()).IsTrue();
        var tree = ReadTree();
        tree.GetCollection(collection)!.SetOrAddProperty(key, value);
        return Seed(tree);
    }

    /// <summary>
    ///     Writes a slot of the shop as it stands, then replaces its saved day with <paramref name="day" /> and its
    ///     saved debt with <paramref name="debt" />, or removes the entry when that is null. Returns the slot file's new
    ///     text.
    /// </summary>
    private string SaveWithDay(object? day, object? debt)
    {
        AssertBool(_rig.Saves.ManualSave()).IsTrue();
        var tree = ReadTree();
        var saved = tree.GetCollection(Day)!;
        foreach (var (key, value) in new[] { (DayKey, day), (DebtKey, debt) })
        {
            if (value is null)
                AssertBool(saved.RemoveProperty(key)).IsTrue();
            else
                saved.SetOrAddProperty(key, value);
        }

        return Seed(tree);
    }

    /// <summary>
    ///     Writes a slot of the shop as it stands, then removes the five entries, as an older save lacks them. Returns
    ///     the slot file's new text.
    /// </summary>
    private string SaveWithoutEntries()
    {
        AssertBool(_rig.Saves.ManualSave()).IsTrue();
        var tree = ReadTree();
        var removed = new[] { (Lots, LotsKey), (Staff, StaffKey), (Xp, XpKey), (Day, DayKey), (Day, DebtKey) }
            .Count(entry => tree.GetCollection(entry.Item1)!.RemoveProperty(entry.Item2));
        AssertInt(removed).IsEqual(5);
        return Seed(tree);
    }

    private TreeSave ReadTree() =>
        SaveExtension.DeserializeObject<TreeSave>(SaveEnvelope.Read(_files.Peek(_slotFile)).Envelope!.Payload)!;

    private string Seed(TreeSave tree)
    {
        var text = SaveEnvelope.Write(SaveExtension.SerializeObject(tree), DateTime.UtcNow);
        _files.Seed(_slotFile, text);
        return text;
    }

    // The shop's own autosave timer, restarted short so the case does not wait out the scene's interval. Its handler
    // was connected before this await, so the save has run when it returns.
    private async Task NextAutosave()
    {
        var timer = _rig.Saves.GetChildren().OfType<Timer>().Single();
        timer.Start(ShortAutosaveSeconds);
        await _rig.Saves.ToSignal(timer, Timer.SignalName.Timeout);
    }
}
