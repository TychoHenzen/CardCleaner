using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     The staff app's page. <see cref="IStaffService" /> decides every hire and dismissal; this class shows each
///     outcome as a message line and rebuilds the cards whenever the staff, the balance or the shop level changes.
/// </summary>
public sealed class StaffAppPresenter : IStaffAppPresenter
{
    private IStaffService? _staff;
    private IMoneyService? _money;
    private IShopProgression? _progression;
    private bool _attached = true;

    public IReadOnlyList<StaffCard> Cards { get; private set; } = [];

    public string Message { get; private set; } = "";

    public event Action? Changed;

    public event Action? MessageChanged;

    public void Resolve(IServiceResolver services)
    {
        services.Get<IStaffService>(staff =>
        {
            _staff = staff;
            Resubscribe();
            Refresh();
        });
        services.Get<IMoneyService>(money =>
        {
            _money = money;
            Resubscribe();
            Refresh();
        });
        services.Get<IShopProgression>(progression =>
        {
            _progression = progression;
            Resubscribe();
            Refresh();
        });
    }

    public void Refresh()
    {
        Cards = _staff == null ? [] : _staff.Roles.Select(StaffSheet.Card).ToList();
        Changed?.Invoke();
    }

    public void Attach()
    {
        _attached = true;
        Resubscribe();
    }

    public void Detach()
    {
        Unsubscribe();
        _attached = false;
    }

    public void Hire(StaffCard card) =>
        Say(_staff == null
            ? StaffSheet.Unavailable
            : StaffSheet.HireMessage(_staff.Hire(card.View.Role.Id), card.View));

    public void Dismiss(StaffCard card) =>
        Say(_staff == null
            ? StaffSheet.Unavailable
            : StaffSheet.DismissMessage(_staff.Dismiss(card.View.Role.Id), card.View));

    private void Say(string message)
    {
        Message = message;
        MessageChanged?.Invoke();
    }

    private void Resubscribe()
    {
        Unsubscribe();
        if (!_attached)
            return;

        if (_staff != null)
            _staff.Changed += Refresh;
        if (_money != null)
            _money.BalanceChanged += OnBalanceChanged;
        if (_progression != null)
            _progression.ProgressChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (_staff != null)
            _staff.Changed -= Refresh;
        if (_money != null)
            _money.BalanceChanged -= OnBalanceChanged;
        if (_progression != null)
            _progression.ProgressChanged -= Refresh;
    }

    private void OnBalanceChanged(int balance) => Refresh();
}
