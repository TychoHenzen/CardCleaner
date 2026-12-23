using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>Builds desktop screens and holds the fixed rows of the desktop's icons.</summary>
public static class DesktopScreens
{
    /// <summary>The tooltip of an icon whose app is unassigned.</summary>
    public const string NotInstalledTooltip = "Not installed";

    /// <summary>The icon of each app, in the order the desktop sets them up. A new app needs one row here.</summary>
    public static IReadOnlyList<(DesktopApp App, string IconPath)> Icons { get; } =
    [
        (DesktopApp.Stock, "Icons/StockIcon"),
        (DesktopApp.Bills, "Icons/BillsIcon"),
        (DesktopApp.Furniture, "Icons/FurnitureIcon"),
        (DesktopApp.Expansions, "Icons/ExpansionsIcon"),
        (DesktopApp.Staff, "Icons/StaffIcon")
    ];

    /// <summary>A desktop with nothing open, where only the <paramref name="installed" /> apps can open.</summary>
    public static IDesktopScreen Create(IEnumerable<DesktopApp> installed) => new DesktopScreen(installed);
}
