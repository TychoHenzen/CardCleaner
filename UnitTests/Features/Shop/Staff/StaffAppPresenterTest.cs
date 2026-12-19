using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>The staff app's cards and message line, over the plain staff model so the hire rules are the real ones.</summary>
[TestSuite]
public class StaffAppPresenterTest
{
    private MoneyAccount _money = null!;
    private IStaffHiring _hiring = null!;
    private IStaffAppPresenter _page = null!;

    private void Build(StaffProgression progression, int balance = StaffKit.StartingBalance)
    {
        _money = new MoneyAccount(balance);
        _hiring = StaffHirings.Create(StaffKit.CashierOnly);
        _hiring.Money = _money;
        _hiring.Progression = progression;
        var services = new ServiceHost();
        services.Container.RegisterSingleton<IStaffService>(new HiringService(_hiring));
        services.Container.RegisterSingleton<IMoneyService>(_money);
        services.Container.RegisterSingleton<IShopProgression>(progression);
        _page = StaffScreens.App();
        _page.Resolve(services);
    }

    [TestCase]
    public void Shows_cashier_card_with_fee_and_wage()
    {
        Build(new StaffProgression());

        var card = _page.Cards.Single();

        AssertThat(card.Name).IsEqual("Cashier");
        AssertThat(card.FeeText).IsEqual("Fee: 200");
        AssertThat(card.WageText).IsEqual("Wage: 40 per day");
        AssertThat(card.LockText).IsNull();
        AssertBool(card.Hired).IsFalse();
        AssertBool(card.CanHire).IsTrue();
    }

    [TestCase]
    public void Locked_role_shows_level_and_disables_hire()
    {
        Build(new StaffProgression(StaffKit.CashierUnlock));

        var card = _page.Cards.Single();

        AssertThat(card.LockText).IsEqual("Locked: level 2");
        AssertBool(card.CanHire).IsFalse();
    }

    [TestCase]
    public void A_role_with_no_unlock_row_reads_as_plainly_locked()
    {
        AssertThat(StaffSheet.LockText(null)).IsEqual("Locked");
    }

    [TestCase]
    public void Hire_hires_and_updates_the_message()
    {
        Build(new StaffProgression());

        _page.Hire(_page.Cards.Single());

        AssertBool(_hiring.IsHired(StaffKit.CashierId)).IsTrue();
        AssertThat(_money.Balance).IsEqual(StaffKit.StartingBalance - StaffKit.CashierFee);
        AssertThat(_page.Message).IsEqual("Hired Cashier.");
        AssertBool(_page.Cards.Single().Hired).IsTrue();
    }

    [TestCase]
    public void Dismiss_dismisses()
    {
        Build(new StaffProgression());
        _hiring.Hire(StaffKit.CashierId);

        _page.Dismiss(_page.Cards.Single());

        AssertBool(_hiring.IsHired(StaffKit.CashierId)).IsFalse();
        AssertThat(_page.Message).IsEqual("Dismissed Cashier.");
    }

    [TestCase]
    public void Unaffordable_hire_shows_the_reason()
    {
        Build(new StaffProgression(), StaffKit.CashierFee - 1);

        _page.Hire(_page.Cards.Single());

        AssertBool(_hiring.IsHired(StaffKit.CashierId)).IsFalse();
        AssertThat(_page.Message).IsEqual("Not enough money: 200 needed.");
    }

    [TestCase]
    public void Locked_hire_names_the_level_it_needs()
    {
        Build(new StaffProgression(StaffKit.CashierUnlock));

        _page.Hire(_page.Cards.Single());

        AssertThat(_page.Message).IsEqual("Reach shop level 2 to hire Cashier.");
    }

    [TestCase]
    public void Without_a_staff_service_a_press_says_staff_are_unavailable()
    {
        var page = StaffScreens.App();
        var card = StaffSheet.Card(new StaffRoleView(StaffKit.Cashier(), false, true, null));
        var messages = 0;
        page.MessageChanged += () => messages++;

        page.Hire(card);
        page.Dismiss(card);

        AssertThat(page.Message).IsEqual("Staff are unavailable right now.");
        AssertThat(messages).IsEqual(2);
        AssertThat(page.Cards.Count).IsEqual(0);
    }

    [TestCase]
    public void A_refresh_leaves_the_message_alone()
    {
        Build(new StaffProgression());
        _page.Hire(_page.Cards.Single());

        _page.Refresh();

        AssertThat(_page.Message).IsEqual("Hired Cashier.");
    }

    [TestCase]
    public void The_cards_follow_a_balance_change_while_attached_and_stop_when_detached()
    {
        Build(new StaffProgression());
        var changes = 0;
        _page.Changed += () => changes++;

        _money.TrySpend(1);
        AssertThat(changes).IsEqual(1);

        _page.Detach();
        _money.TrySpend(1);
        AssertThat(changes).IsEqual(1);

        _page.Attach();
        _money.TrySpend(1);
        AssertThat(changes).IsEqual(2);
    }

    [TestCase]
    public void The_cards_follow_a_hire_and_a_progress_change()
    {
        var progression = new StaffProgression();
        Build(progression);
        var changes = 0;
        _page.Changed += () => changes++;

        _hiring.Hire(StaffKit.CashierId);
        var afterHire = changes;
        progression.Raise();

        AssertBool(afterHire >= 1).IsTrue();
        AssertBool(changes > afterHire).IsTrue();
    }

    private sealed class HiringService(IStaffHiring hiring) : IStaffService
    {
        public event Action? Changed
        {
            add => hiring.Changed += value;
            remove => hiring.Changed -= value;
        }

        public IReadOnlyList<StaffRole> HiredRoles => hiring.HiredRoles;

        public IReadOnlyList<StaffRoleView> Roles => hiring.Roles;

        public bool IsHired(string roleId) => hiring.IsHired(roleId);

        public StaffResult Hire(string roleId) => hiring.Hire(roleId);

        public StaffResult Dismiss(string roleId) => hiring.Dismiss(roleId);
    }
}
