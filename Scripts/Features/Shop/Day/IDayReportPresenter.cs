using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The end-of-day report: shown when the shop closes, holding the cursor until the player continues. The panel
///     node fills its rows and takes the player's controls on <see cref="Showing" />, gives them back on
///     <see cref="Released" />, and attaches the presenter while it is in the tree. ShopDayScreens.Report builds one.
/// </summary>
public interface IDayReportPresenter
{
    /// <summary>Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    IShopDayService? DayService { get; set; }

    /// <summary>Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    ICursorOwner? Cursor { get; set; }

    bool IsShown { get; }

    /// <summary>The report's title (<see cref="DayReportSheet.Title" />); empty before the first report.</summary>
    string Title { get; }

    IReadOnlyList<(string Label, string Value)> Figures { get; }

    IReadOnlyList<string> Complaints { get; }

    /// <summary>
    ///     Raised when a report is shown, before the cursor is claimed, so a screen that holds the cursor can close
    ///     first.
    /// </summary>
    event Action? Showing;

    /// <summary>Raised after the cursor is released: on <see cref="Dismiss" />, or on a detach while shown.</summary>
    event Action? Released;

    /// <summary>Asks the resolver for the day and the cursor, unless they are already assigned.</summary>
    void Resolve(IServiceResolver services);

    /// <summary>Shows a report; a report shown over another replaces it.</summary>
    void Show(DayReport report);

    /// <summary>
    ///     The player pressed Continue: hides the report and releases the cursor; does nothing while hidden.
    /// </summary>
    void Dismiss();

    /// <summary>Listens for the day closing again. A new presenter listens from the start.</summary>
    void Attach();

    /// <summary>
    ///     Stops listening. A report shown at that moment ends as <see cref="Dismiss" /> ends it, so the panel never
    ///     shows a report without holding the cursor.
    /// </summary>
    void Detach();
}
