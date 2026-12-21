namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     One staff role as authored, before it is checked: the fields of a <see cref="StaffRole" />. The resource that
///     holds the authored values implements it, so <see cref="StaffRoles" /> reads them without naming the engine.
/// </summary>
public interface IStaffRoleSource
{
    string Id { get; }

    string DisplayName { get; }

    string UnlockId { get; }

    int HireFee { get; }

    int DailyWage { get; }

    float SecondsPerScan { get; }

    float SecondsPerPayment { get; }

    float TakeOverDelay { get; }
}
