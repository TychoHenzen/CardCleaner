using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop sign's state and what a click on it does, kept current from the day. The sign node paints its board
///     on <see cref="Changed" /> and attaches the presenter while it is in the tree. ShopDayScreens.Sign builds one.
/// </summary>
public interface IShopSignPresenter
{
    /// <summary>
    ///     Resolved by <see cref="Resolve" />, or assigned directly. Assigning it raises <see cref="Changed" />.
    /// </summary>
    IShopDayService? DayService { get; set; }

    /// <summary>True while the shop is open; false with no day.</summary>
    bool IsOpen { get; }

    string BoardText { get; }

    /// <summary>The colour the board lights in (<see cref="ShopSignRules.Colour" />).</summary>
    Color BoardColour { get; }

    string Prompt { get; }

    /// <summary>Raised when the shop opens, closes or is restored.</summary>
    event Action? Changed;

    /// <summary>Asks the resolver for the day, unless it is already assigned.</summary>
    void Resolve(IServiceResolver services);

    /// <summary>Opens a closed shop and closes an open one; does nothing with no day.</summary>
    void Interact();

    /// <summary>Listens to the day again. A new presenter listens from the start.</summary>
    void Attach();

    /// <summary>Stops listening until the next <see cref="Attach" />.</summary>
    void Detach();
}
