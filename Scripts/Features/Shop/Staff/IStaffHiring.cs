using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The shop's staff as plain state: the roster, the hire and dismiss rules and the saved hired ids. The
///     <c>StaffService</c> node holds it, builds it with <see cref="StaffHirings" /> and forwards to it.
/// </summary>
public interface IStaffHiring
{
    /// <summary>Raised after a hire, a dismissal or a restore changes the roster.</summary>
    event Action? Changed;

    /// <summary>Charges the hire fee. With none set, a hire is refused as unaffordable.</summary>
    IMoneyService? Money { get; set; }

    /// <summary>Says which unlocks are reached. With none set, every role is locked (fails closed).</summary>
    IShopProgression? Progression { get; set; }

    /// <summary>The hired roles, in hire order. Ids the catalog does not hold are skipped.</summary>
    IReadOnlyList<StaffRole> HiredRoles { get; }

    /// <summary>Every catalog role, with whether it is hired and unlocked.</summary>
    IReadOnlyList<StaffRoleView> Roles { get; }

    bool IsHired(string roleId);

    /// <summary>
    ///     Hires a role when the roster accepts it: the role is in the catalog, its unlock is reached and the balance
    ///     covers the fee. The fee is charged once and the role is added; a refused hire changes neither.
    /// </summary>
    StaffResult Hire(string roleId);

    /// <summary>Dismisses a hired role. Nothing is refunded, and <see cref="Changed" /> is raised only on success.</summary>
    StaffResult Dismiss(string roleId);

    /// <summary>The hired role ids, in hire order, as one JSON list.</summary>
    string SaveHired();

    /// <summary>
    ///     Replaces the hired roles with the saved ids that the catalog still holds. An id that is unknown or repeated
    ///     is logged and dropped.
    /// </summary>
    void RestoreHired(IReadOnlyList<string> saved);
}
