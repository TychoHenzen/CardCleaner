using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>Hiring and dismissing through the plain staff model: fees, unlock levels, refusals and events.</summary>
[TestSuite]
public class StaffHiringTest
{
    private MoneyAccount _money = null!;
    private IStaffHiring _staff = null!;

    [BeforeTest]
    public void Setup()
    {
        _money = new MoneyAccount(StaffKit.StartingBalance);
        _staff = StaffHirings.Create(StaffKit.CashierOnly);
        _staff.Money = _money;
        _staff.Progression = new StaffProgression();
    }

    [TestCase]
    public void Hire_locked_does_not_charge()
    {
        _staff.Progression = new StaffProgression(StaffKit.CashierUnlock);

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.Locked);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance);
        AssertBool(_staff.IsHired(StaffKit.CashierId)).IsFalse();
    }

    [TestCase]
    public void Hire_ok_charges_the_fee_once_and_raises_Changed_once()
    {
        var changes = 0;
        _staff.Changed += () => changes++;

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.Hired);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.CashierFee);
        AssertBool(_staff.IsHired(StaffKit.CashierId)).IsTrue();
        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public void Hire_unaffordable_leaves_balance_and_roster_unchanged()
    {
        var poor = new MoneyAccount(StaffKit.CashierFee - 1);
        _staff.Money = poor;
        var changes = 0;
        _staff.Changed += () => changes++;

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.CannotAfford);
        AssertThat(poor.Balance).IsEqual(StaffKit.CashierFee - 1);
        AssertBool(_staff.IsHired(StaffKit.CashierId)).IsFalse();
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void Hire_twice_is_AlreadyHired_and_charges_once()
    {
        _staff.Hire(StaffKit.CashierId);

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.AlreadyHired);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.CashierFee);
    }

    [TestCase]
    public void Restocker_is_hired_when_its_unlock_is_reached_and_not_hired_twice()
    {
        var staff = StaffHirings.Create(StaffKit.CashierAndRestocker);
        staff.Money = _money;
        staff.Progression = new StaffProgression(StaffKit.RestockerUnlock);

        AssertThat(staff.Hire(StaffRoleIds.Restocker)).IsEqual(StaffResult.Locked);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance);

        staff.Progression = new StaffProgression();
        AssertThat(staff.Hire(StaffRoleIds.Restocker)).IsEqual(StaffResult.Hired);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.RestockerFee);
        AssertThat(staff.Hire(StaffRoleIds.Restocker)).IsEqual(StaffResult.AlreadyHired);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.RestockerFee);
    }

    [TestCase]
    public void Hire_unknown_role_is_UnknownRole()
    {
        AssertThat(_staff.Hire("ghost")).IsEqual(StaffResult.UnknownRole);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance);
    }

    [TestCase]
    public void Hire_with_no_progression_is_Locked()
    {
        _staff.Progression = null;

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.Locked);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance);
    }

    [TestCase]
    public void Hire_with_no_money_service_is_CannotAfford()
    {
        _staff.Money = null;

        AssertThat(_staff.Hire(StaffKit.CashierId)).IsEqual(StaffResult.CannotAfford);
        AssertBool(_staff.IsHired(StaffKit.CashierId)).IsFalse();
    }

    [TestCase]
    public void Dismiss_removes_the_role_and_refunds_nothing()
    {
        _staff.Hire(StaffKit.CashierId);
        var changes = 0;
        _staff.Changed += () => changes++;

        AssertThat(_staff.Dismiss(StaffKit.CashierId)).IsEqual(StaffResult.Dismissed);
        AssertBool(_staff.IsHired(StaffKit.CashierId)).IsFalse();
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.CashierFee);
        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public void Dismiss_unhired_is_NotHired()
    {
        var changes = 0;
        _staff.Changed += () => changes++;

        AssertThat(_staff.Dismiss(StaffKit.CashierId)).IsEqual(StaffResult.NotHired);
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void Empty_catalogue_hires_nothing()
    {
        var empty = StaffHirings.Create(() => new System.Collections.Generic.Dictionary<string, StaffRole>());
        empty.Money = _money;
        empty.Progression = new StaffProgression();

        AssertThat(empty.Hire(StaffKit.CashierId)).IsEqual(StaffResult.UnknownRole);
        AssertThat(empty.HiredRoles.Count).IsEqual(0);
        AssertThat(empty.Roles.Count).IsEqual(0);
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance);
    }

    [TestCase]
    public void Roles_report_hired_unlocked_and_the_required_level()
    {
        _staff.Progression = new StaffProgression(StaffKit.CashierUnlock);

        var view = _staff.Roles[0];

        AssertBool(view.Hired).IsFalse();
        AssertBool(view.Unlocked).IsFalse();
        AssertThat(view.RequiredLevel).IsEqual(2);
    }
}
