using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Keeps the corner HUD's lines current. It listens to every day event and to the balance while attached, and the
///     lines are read from <see cref="ShopHudSheet" /> on demand, so they are never stale.
/// </summary>
public sealed class ShopHudPresenter : IShopHudPresenter
{
    private IShopDayService? _dayService;
    private IMoneyService? _money;
    private bool _attached = true;

    public IShopDayService? DayService
    {
        get => _dayService;
        set
        {
            Unsubscribe();
            _dayService = value;
            Subscribe();
            Changed?.Invoke();
        }
    }

    public IMoneyService? Money
    {
        get => _money;
        set
        {
            Unsubscribe();
            _money = value;
            Subscribe();
            Changed?.Invoke();
        }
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
