using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The Bills app's page: the current day's bill lines and their total. The app node rebuilds its rows on
///     <see cref="Changed" />, refreshes when it is shown, and attaches the presenter while it is in the tree.
///     ShopDayScreens.Bills builds one.
/// </summary>
public interface IBillsPresenter
{
    /// <summary>Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    IDailyBillBook? Bills { get; set; }

    /// <summary>Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    IShopDayService? DayService { get; set; }

    /// <summary>The day the page shows; empty until the first refresh.</summary>
    string Title { get; }

    IReadOnlyList<(string Name, string Amount)> Rows { get; }

    string EmptyText { get; }

    string TotalText { get; }

    /// <summary>Raised after each refresh.</summary>
    event Action? Changed;

    /// <summary>Asks the resolver for the bill book and the day, unless they are already assigned.</summary>
    void Resolve(IServiceResolver services);

    /// <summary>
    ///     Reads the lines of the day the shop reports now. Does nothing until both the bill book and the day are
    ///     known. Also runs when the shop opens, closes or is restored, while attached.
    /// </summary>
    void Refresh();

    /// <summary>Listens to the day again. A new presenter listens from the start.</summary>
    void Attach();

    /// <summary>Stops listening until the next <see cref="Attach" />.</summary>
    void Detach();
}
