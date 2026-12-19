using System.Linq;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>The hired roster through the staff model's save text and restore, and the warning of a bad id list.</summary>
[TestSuite]
public class StaffHiringSaveTest
{
    private static IStaffHiring NewStaff()
    {
        var staff = StaffHirings.Create(StaffKit.CashierOnly);
        staff.Money = new MoneyAccount(StaffKit.StartingBalance);
        staff.Progression = new StaffProgression();
        return staff;
    }

    [TestCase]
    public void SaveHired_then_RestoreHired_round_trips_the_hired_set()
    {
        var staff = NewStaff();
        staff.Hire(StaffKit.CashierId);
        var text = staff.SaveHired();

        var reloaded = NewStaff();
        reloaded.RestoreHired(System.Text.Json.JsonSerializer.Deserialize<string[]>(text)!);

        AssertThat(text).IsEqual("[\"cashier\"]");
        AssertBool(reloaded.IsHired(StaffKit.CashierId)).IsTrue();
        AssertThat(reloaded.HiredRoles.Count).IsEqual(1);
    }

    [TestCase]
    public void RestoreHired_with_unknown_and_duplicate_ids_keeps_valid_ones_and_warns_once()
    {
        var staff = NewStaff();

        var warnings = StaffKit.WarningsOf(() => staff.RestoreHired(["cashier", "ghost", "cashier"]));

        AssertBool(staff.IsHired(StaffKit.CashierId)).IsTrue();
        AssertThat(staff.HiredRoles.Count).IsEqual(1);
        AssertThat(warnings.Count).IsEqual(1);
    }

    [TestCase]
    public void RestoreHired_raises_Changed_and_replaces_the_roster()
    {
        var staff = NewStaff();
        staff.Hire(StaffKit.CashierId);
        var changes = 0;
        staff.Changed += () => changes++;

        staff.RestoreHired([]);

        AssertThat(changes).IsEqual(1);
        AssertThat(staff.HiredRoles.Count()).IsEqual(0);
    }
}
