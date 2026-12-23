using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>Builds the plain staff model behind the staff service node.</summary>
public static class StaffHirings
{
    /// <summary>A staff model over the roles that <paramref name="catalogue" /> returns on each call.</summary>
    public static IStaffHiring Create(Func<IReadOnlyDictionary<string, StaffRole>> catalogue) =>
        new StaffHiring(catalogue);
}
