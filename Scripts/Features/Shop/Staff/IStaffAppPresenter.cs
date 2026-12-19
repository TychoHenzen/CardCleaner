using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     What the staff app shows, and what its buttons do. It follows the staff, money and progression services and
///     raises <see cref="Changed" /> when the cards change and <see cref="MessageChanged" /> when the message line
///     does. It starts attached, so a unit test needs no node.
/// </summary>
public interface IStaffAppPresenter
{
    /// <summary>One card per catalog role. Empty while no staff service is set.</summary>
    IReadOnlyList<StaffCard> Cards { get; }

    /// <summary>The outcome of the last hire or dismissal. Refreshing the cards leaves it alone.</summary>
    string Message { get; }

    event Action? Changed;

    event Action? MessageChanged;

    /// <summary>Asks the resolver for the three services, refreshing as each arrives.</summary>
    void Resolve(IServiceResolver services);

    /// <summary>Rebuilds <see cref="Cards" /> from the staff service and raises <see cref="Changed" />.</summary>
    void Refresh();

    /// <summary>Starts listening to the services.</summary>
    void Attach();

    /// <summary>Stops listening to the services.</summary>
    void Detach();

    /// <summary>Hires the card's role and shows the outcome in <see cref="Message" />.</summary>
    void Hire(StaffCard card);

    /// <summary>Dismisses the card's role and shows the outcome in <see cref="Message" />.</summary>
    void Dismiss(StaffCard card);
}
