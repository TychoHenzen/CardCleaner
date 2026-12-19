using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Staff;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>Roles, catalogues, a recording log and a stand-in progression for the staff unit suites.</summary>
internal static class StaffKit
{
    public const string CashierId = StaffRoleIds.Cashier;
    public const string CashierUnlock = "staff_cashier";
    public const int CashierFee = 200;
    public const string RestockerUnlock = "staff_restocker";
    public const int RestockerFee = 300;
    public const int StartingBalance = 1000;

    public static StaffRole Cashier() => new(CashierId, "Cashier", CashierUnlock, CashierFee, 40, 1.5f, 2f, 3f);

    public static StaffRole Restocker() =>
        new(StaffRoleIds.Restocker, "Restocker", RestockerUnlock, RestockerFee, 30, 0f, 0f, 0f);

    public static IReadOnlyDictionary<string, StaffRole> CashierOnly() =>
        new Dictionary<string, StaffRole> { [CashierId] = Cashier() };

    public static IReadOnlyDictionary<string, StaffRole> CashierAndRestocker() =>
        new Dictionary<string, StaffRole> { [CashierId] = Cashier(), [StaffRoleIds.Restocker] = Restocker() };

    public static IStaffRoleSource Source(string id, string name) => new RoleSource(id, name);

    /// <summary>Runs the action with a recording log installed and returns the warnings it logged.</summary>
    public static List<string> WarningsOf(Action action)
    {
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            action();
        }
        finally
        {
            ILog.Sink = previous;
        }

        return log.Warnings;
    }

    private sealed record RoleSource(string Id, string DisplayName) : IStaffRoleSource
    {
        public string UnlockId => "staff_" + Id;

        public int HireFee => 10;

        public int DailyWage => 1;

        public float SecondsPerScan => 1f;

        public float SecondsPerPayment => 1f;

        public float TakeOverDelay => 1f;
    }
}
