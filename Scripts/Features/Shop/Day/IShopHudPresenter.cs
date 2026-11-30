using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The corner HUD's lines, kept current from the day and the money. The HUD node builds its labels, applies these
///     lines on <see cref="Changed" />, and attaches the presenter while it is in the tree. ShopDayScreens.Hud builds
///     one.
/// </summary>
public interface IShopHudPresenter
{
    /// <summary>
    ///     Resolved by <see cref="Resolve" />, or assigned directly. Assigning it raises <see cref="Changed" />.
    /// </summary>
    IShopDayService? DayService { get; set; }

    /// <summary>
    ///     Resolved by <see cref="Resolve" />, or assigned directly. Assigning it raises <see cref="Changed" />.
    /// </summary>
    IMoneyService? Money { get; set; }

    string MoneyText { get; }

    string DayText { get; }

    string TimeText { get; }

    /// <summary>Raised whenever a line may read differently.</summary>
    event Action? Changed;

    /// <summary>Asks the resolver for the day and the money, unless they are already assigned.</summary>
    void Resolve(IServiceResolver services);

    /// <summary>Listens to the services again. A new presenter listens from the start.</summary>
    void Attach();

    /// <summary>Stops listening until the next <see cref="Attach" />.</summary>
    void Detach();
}
