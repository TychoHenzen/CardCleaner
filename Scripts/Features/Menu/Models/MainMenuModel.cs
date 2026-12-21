using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Scripts.Features.Menu.Models;

internal sealed class MainMenuModel(ISaveSlotCatalog catalog, IActiveSaveSlot activeSlot, Action startShop) : IMainMenu
{
    private SaveSlotInfo? _pendingDelete;

    public event Action<string>? MessageShown;

    public event Action<IReadOnlyList<SaveSlotInfo>, bool>? Listed;

    public void Guard(string failure, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            ILog.Error($"{failure} {ex}");
            MessageShown?.Invoke(failure);
        }
    }

    public void Refresh() =>
        Guard("Could not list the save slots.", () =>
        {
            var slots = catalog.List();
            Listed?.Invoke(slots, slots.Any(info => info.IsReadable));
        });

    public void ContinueGame() =>
        Guard("Could not continue.", () =>
        {
            var entry = catalog.List().FirstOrDefault(info => info.IsReadable);
            if (entry is not null)
                StartGame(entry.Name);
        });

    public void NewGame(string name) =>
        Guard("Could not create the save slot.", () =>
        {
            if (!catalog.TryCreate(name, out var created, out var reason))
            {
                MessageShown?.Invoke(reason);
                return;
            }

            StartGame(created);
        });

    public void Load(SaveSlotInfo slot)
    {
        if (slot.IsReadable)
            StartGame(slot.Name);
    }

    public string AskDelete(SaveSlotInfo slot)
    {
        _pendingDelete = slot;
        return $"Delete the save slot \"{slot.Name.Value}\"? This cannot be undone.";
    }

    public void CancelDelete() => _pendingDelete = null;

    public void ConfirmDelete()
    {
        var pending = _pendingDelete;
        _pendingDelete = null;
        if (pending is null)
            return;

        Guard("Could not delete the save slot.", () => catalog.Delete(pending.Name));
        Refresh();
    }

    private void StartGame(SaveSlotName name) =>
        Guard("Could not open the save slot.", () =>
        {
            activeSlot.Activate(name);
            startShop();
        });
}
