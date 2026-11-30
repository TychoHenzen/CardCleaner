using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>Follows the day and the balance while attached; the lines come from <see cref="ShopHudSheet" />.</summary>
public sealed class ShopHudPresenter : IShopHudPresenter
{
    private IShopDayService? _dayService;
    private IMoneyService? _money;
    private bool _attached = true;

    public IShopDayService? DayService
    {
        get => _dayService;
        set => Swap(() => _dayService = value);
    }

    public IMoneyService? Money
    {
        get => _money;
        set => Swap(() => _money = value);
    }

    public string MoneyText => ShopHudSheet.Money(_money?.Balance);

    public string DayText => ShopHudSheet.Day(_dayService?.Day);

    public string TimeText => ShopHudSheet.Time(_dayService?.MinutesOfDay);

    public event Action? Changed;

    public void Resolve(IServiceResolver services)
    {
        services.Get<IShopDayService>(service => DayService ??= service);
        services.Get<IMoneyService>(money => Money ??= money);
    }

    public void Attach()
    {
        Unsubscribe();
        _attached = true;
        Subscribe();
    }

    public void Detach()
    {
        Unsubscribe();
        _attached = false;
    }

    private void Swap(Action assign)
    {
        Unsubscribe();
        assign();
        Subscribe();
        Changed?.Invoke();
    }

    private void Subscribe()
    {
        if (!_attached)
            return;
        if (_dayService != null)
        {
            _dayService.Opened += RaiseChanged;
            _dayService.Closed += OnClosed;
            _dayService.Restored += RaiseChanged;
            _dayService.TimeChanged += OnTimeChanged;
        }

        if (_money != null)
            _money.BalanceChanged += OnBalanceChanged;
    }

    private void Unsubscribe()
    {
        if (_dayService != null)
        {
            _dayService.Opened -= RaiseChanged;
            _dayService.Closed -= OnClosed;
            _dayService.Restored -= RaiseChanged;
            _dayService.TimeChanged -= OnTimeChanged;
        }

        if (_money != null)
            _money.BalanceChanged -= OnBalanceChanged;
    }

    private void RaiseChanged() => Changed?.Invoke();

    private void OnClosed(DayReport report) => Changed?.Invoke();

    private void OnTimeChanged(int day, int minutesOfDay) => Changed?.Invoke();

    private void OnBalanceChanged(int balance) => Changed?.Invoke();
}
