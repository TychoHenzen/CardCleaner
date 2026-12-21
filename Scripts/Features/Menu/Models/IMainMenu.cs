using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>
///     The decisions of the main menu: continue, new game, load, delete and the slot list. Every failure is logged and
///     shown as a message.
/// </summary>
public interface IMainMenu
{
    event Action<string>? MessageShown;

    /// <summary>The slots to list, and whether any of them can be continued.</summary>
    event Action<IReadOnlyList<SaveSlotInfo>, bool>? Listed;

    /// <summary>Runs <paramref name="action" />; a failure is logged and shown as <paramref name="failure" />.</summary>
    void Guard(string failure, Action action);

    void Refresh();

    /// <summary>Starts the first readable slot, which the catalog lists newest first.</summary>
    void ContinueGame();

    /// <summary>Creates a slot named <paramref name="name" /> and starts it, or shows why it cannot be made.</summary>
    void NewGame(string name);

    void Load(SaveSlotInfo slot);

    /// <summary>Holds <paramref name="slot" /> for deletion and gives the question to confirm it with.</summary>
    string AskDelete(SaveSlotInfo slot);

    void CancelDelete();

    /// <summary>Deletes the held slot, if any, and lists the slots again.</summary>
    void ConfirmDelete();
}

public static class MainMenus
{
    public static IMainMenu Create(ISaveSlotCatalog catalog, IActiveSaveSlot activeSlot, Action startShop) =>
        new MainMenuModel(catalog, activeSlot, startShop);
}
