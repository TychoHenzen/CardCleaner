using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The staff rules of <see cref="IStaffHiring" />. The hired ids live in a <see cref="StaffRoster" />, and the fee
///     is charged through <see cref="IMoneyService" /> only after the roster accepts the hire. A role whose unlock is
///     not reached, or with no progression service present, is refused as Locked (fails closed).
/// </summary>
internal sealed class StaffHiring(Func<IReadOnlyDictionary<string, StaffRole>> catalogue) : IStaffHiring
{
    private readonly StaffRoster _roster = new();

    public event Action? Changed;

    public IMoneyService? Money { get; set; }

    public IShopProgression? Progression { get; set; }

    public IReadOnlyList<StaffRole> HiredRoles => _roster.HiredRoles(catalogue());

    public IReadOnlyList<StaffRoleView> Roles =>
        catalogue()
            .Values
            .Select(role => new StaffRoleView(
                role,
                _roster.IsHired(role.Id),
                IsUnlocked(role),
                Progression?.RequiredLevel(role.UnlockId)))
            .ToList();

    public bool IsHired(string roleId) => _roster.IsHired(roleId);

    public StaffResult Hire(string roleId)
    {
        var role = FindRole(roleId);
        var result = _roster.Decide(role, IsUnlocked(role), Money?.Balance ?? 0);
        if (role is null || result != StaffResult.Hired)
            return result;
        if (Money is null || !Money.TrySpend(role.HireFee))
            return StaffResult.CannotAfford;

        _roster.Add(roleId);
        Changed?.Invoke();
        return StaffResult.Hired;
    }

    public StaffResult Dismiss(string roleId)
    {
        var result = _roster.Dismiss(roleId);
        if (result == StaffResult.Dismissed)
            Changed?.Invoke();
        return result;
    }

    public string SaveHired() => JsonSerializer.Serialize(_roster.HiredRoleIds.ToList());

    public void RestoreHired(IReadOnlyList<string> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        var known = catalogue();
        var dropped = _roster.Restore(saved, id => id is not null && known.ContainsKey(id));
        if (dropped > 0)
            ILog.Warning($"Staff save names {dropped} unknown or repeated role id(s); they are ignored");

        Changed?.Invoke();
    }

    private StaffRole? FindRole(string roleId) => catalogue().TryGetValue(roleId, out var role) ? role : null;

    private bool IsUnlocked(StaffRole? role) =>
        role is not null && Progression is { } progression && progression.IsUnlocked(role.UnlockId);
}
