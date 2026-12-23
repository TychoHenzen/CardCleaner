using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using NSubstitute;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>What the main menu does with the slot catalog.</summary>
[TestSuite]
public class MainMenuModelTest
{
    private static readonly SaveSlotInfo Old = new(new SaveSlotName("Old"), null, true);
    private static readonly SaveSlotInfo Broken = new(new SaveSlotName("Broken"), null, false);

    private readonly List<string> _messages = [];
    private readonly List<(IReadOnlyList<SaveSlotInfo> Slots, bool CanContinue)> _listed = [];
    private FakeCatalog _catalog = null!;
    private IActiveSaveSlot _active = null!;
    private IMainMenu _menu = null!;
    private int _started;

    [BeforeTest]
    public void Setup()
    {
        _messages.Clear();
        _listed.Clear();
        _started = 0;
        _catalog = new FakeCatalog();
        _active = Substitute.For<IActiveSaveSlot>();
        _menu = MainMenus.Create(_catalog, _active, () => _started++);
        _menu.MessageShown += _messages.Add;
        _menu.Listed += (slots, canContinue) => _listed.Add((slots, canContinue));
    }

    [TestCase]
    public void TheListSaysWhetherAnySlotCanBeContinued()
    {
        _catalog.Slots = [Broken];
        _menu.Refresh();
        _catalog.Slots = [Old, Broken];
        _menu.Refresh();

        AssertThat(string.Join(" ", _listed.Select(l => l.CanContinue))).IsEqual("False True");
        AssertThat(_listed[1].Slots.Count).IsEqual(2);
    }

    [TestCase]
    public void ContinueStartsTheFirstReadableSlotAndNothingWithoutOne()
    {
        _catalog.Slots = [Broken];
        _menu.ContinueGame();
        _catalog.Slots = [Broken, Old];
        _menu.ContinueGame();

        AssertThat(Activated()).IsEqual("Old");
        AssertThat(_started).IsEqual(1);
    }

    [TestCase]
    public void OnlyAReadableSlotLoads()
    {
        _menu.Load(Broken);
        _menu.Load(Old);

        AssertThat(Activated()).IsEqual("Old");
    }

    [TestCase]
    public void ANewSlotStartsAndARefusedNameShowsTheReason()
    {
        _menu.NewGame("Old");
        _menu.NewGame("New");

        AssertThat(string.Join("|", _messages)).IsEqual("taken");
        AssertThat(Activated()).IsEqual("New");
        AssertThat(_started).IsEqual(1);
    }

    [TestCase]
    public void DeletingAsksFirstAndDeletesOnlyTheConfirmedSlot()
    {
        _catalog.Slots = [Old];
        var question = _menu.AskDelete(Old);
        _menu.CancelDelete();
        _menu.ConfirmDelete();
        AssertThat(_catalog.Deleted.Count).IsEqual(0);

        _menu.AskDelete(Old);
        _menu.ConfirmDelete();
        _menu.ConfirmDelete();

        AssertThat(question).IsEqual("Delete the save slot \"Old\"? This cannot be undone.");
        AssertThat(string.Join(" ", _catalog.Deleted)).IsEqual("Old");
        AssertThat(_listed.Count).IsEqual(1);
    }

    [TestCase]
    public void EveryFailureShowsItsMessage()
    {
        _catalog.Broken = true;
        _menu.Refresh();
        _menu.ContinueGame();
        _active.When(a => a.Activate(Old.Name)).Do(_ => throw new InvalidOperationException());
        _menu.Load(Old);
        _menu.AskDelete(Old);
        _menu.ConfirmDelete();

        AssertThat(string.Join("|", _messages)).IsEqual(
            "Could not list the save slots.|Could not continue.|Could not open the save slot."
            + "|Could not delete the save slot.|Could not list the save slots.");
        AssertThat(_started).IsEqual(0);
    }

    // The names of the slots the menu made active, in order. SaveSlotName has no usable default value, so
    // NSubstitute's argument matchers cannot stand in for it.
    private string Activated() => string.Join(" ",
        _active.ReceivedCalls().Select(call => ((SaveSlotName)call.GetArguments()[0]!).Value));

    private sealed class FakeCatalog : ISaveSlotCatalog
    {
        public SaveSlotInfo[] Slots { get; set; } = [];
        public bool Broken { get; set; }
        public List<string> Deleted { get; } = [];

        public IReadOnlyList<SaveSlotInfo> List() => Broken ? throw new InvalidOperationException() : Slots;

        public bool TryCreate(string? rawName, out SaveSlotName name, out string reason)
        {
            name = new SaveSlotName(rawName ?? "");
            reason = "taken";
            return rawName == "New";
        }

        public void Delete(SaveSlotName name)
        {
            if (Broken)
                throw new InvalidOperationException();

            Deleted.Add(name.Value);
        }
    }
}
