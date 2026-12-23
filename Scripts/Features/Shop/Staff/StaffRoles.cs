using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>Turns the authored staff roles into the records the roster and the cashier rules use.</summary>
public static class StaffRoles
{
    /// <summary>
    ///     The roles keyed by id, ordinal. A missing source, a source with an empty id, or an id already taken by an
    ///     earlier source is skipped with a warning.
    /// </summary>
    public static IReadOnlyDictionary<string, StaffRole> Build(IEnumerable<IStaffRoleSource?> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var byId = new Dictionary<string, StaffRole>(StringComparer.Ordinal);
        foreach (var data in sources)
        {
            if (data is null || string.IsNullOrWhiteSpace(data.Id))
            {
                ILog.Warning("Staff catalog has a role with no id; it is skipped.");
                continue;
            }

            if (!byId.TryAdd(data.Id, From(data)))
                ILog.Warning($"Staff catalog repeats the role id '{data.Id}'; the repeat is skipped.");
        }

        return byId;
    }

    /// <summary>The role record for one authored source.</summary>
    public static StaffRole From(IStaffRoleSource data) => new(
        data.Id,
        data.DisplayName,
        data.UnlockId,
        data.HireFee,
        data.DailyWage,
        data.SecondsPerScan,
        data.SecondsPerPayment,
        data.TakeOverDelay);
}
