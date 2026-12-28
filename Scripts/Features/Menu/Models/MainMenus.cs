using System;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Scripts.Features.Menu.Models;

public static class MainMenus
{
    public static IMainMenu Create(ISaveSlotCatalog catalog, IActiveSaveSlot activeSlot, Action startShop) =>
        new MainMenuModel(catalog, activeSlot, startShop);
}
