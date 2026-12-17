using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Customers;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop's day. Opening moves the clock; time only runs while the shop is open. Closing settles the day's
///     bills against the balance, builds the <see cref="DayReport" /> and starts the next day. Takings are the
///     balance rises during open hours; complaints are counted for the day and reported at close.
///     <see cref="ShopDayService" /> is the node that drives it each frame, saves it and registers it for the scene;
///     it holds it as an <see cref="IShopDay" />.
/// </summary>
public sealed class ShopDay : IShopDay
{
    private readonly ShopClock _clock;
    private readonly ComplaintTally _tally = new();
    private IMoneyService? _money;
    private int _takings;
    private int _debt;
    private int _lastBalance;
    private int _lastRaisedMinute;

    public ShopDay(
        float openingMinutes = IShopDay.DefaultOpeningMinutes,
        float closingMinutes = IShopDay.DefaultClosingMinutes,
        float dayLengthSeconds = IShopDay.DefaultDayLengthSeconds)
    {
        _clock = new ShopClock(openingMinutes, closingMinutes, dayLengthSeconds);
        OpeningMinute = (int)openingMinutes;
        ClosingMinute = (int)closingMinutes;
    }

    /// <summary>
    ///     Resolved by <see cref="Resolve" />, or assigned directly. Changing it moves the balance subscription to the
    ///     new service.
    /// </summary>
    public IMoneyService? Money
    {
        get => _money;
        set
        {
            Unsubscribe();
            _money = value;
            Subscribe();
            _lastBalance = _money?.Balance ?? 0;
        }
    }

    /// <summary>Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    public IDailyBillBook? Bills { get; set; }

    /// <summary>Saves the game when the day closes. Resolved by <see cref="Resolve" />, or assigned directly.</summary>
    public ISaveGameCommand? SaveCommand { get; set; }

    /// <summary>True once the money and the bills are known, so the day can close.</summary>
    public bool CanSettle => Money != null && Bills != null;

    public bool IsOpen => _clock.IsOpen;

    public int Day => _clock.Day;

    public int Debt => _debt;

    public int Takings => _takings;

    public int MinutesOfDay => (int)_clock.MinutesOfDay;

    public int OpeningMinute { get; }

    public int ClosingMinute { get; }

    public event Action? Opened;

    public event Action<DayReport>? Closed;

    public event Action? Restored;

    public event Action<int, int>? TimeChanged;

    /// <summary>
    ///     Asks the resolver for every service not yet assigned; each arrives when its scope is composed.
    /// </summary>
    public void Resolve(IServiceResolver services)
    {
        if (Money == null)
            services.Get<IMoneyService>(money => Money ??= money);
        if (Bills == null)
            services.Get<IDailyBillBook>(bills => Bills ??= bills);
        if (SaveCommand == null)
            services.Get<ISaveGameCommand>(saveCommand => SaveCommand ??= saveCommand);
    }

    /// <summary>Moves the clock while open. Closes the shop when closing time is reached.</summary>
    public void Tick(double delta)
    {
        if (!IsOpen)
            return;

        if (_clock.Advance((float)delta))
        {
            CloseShop();
            return;
        }

        RaiseTimeIfMinuteChanged();
    }

    public void OpenShop()
    {
        if (IsOpen)
            return;

        _clock.Open();
        _takings = 0;
        _lastBalance = Money?.Balance ?? 0;
        _lastRaisedMinute = MinutesOfDay;
        Opened?.Invoke();
        TimeChanged?.Invoke(Day, _lastRaisedMinute);
    }

    public void CloseShop()
    {
        if (!IsOpen)
            return;

        if (Money == null || Bills == null)
        {
            ILog.Error("The shop day cannot close without money and bills; the shop stays open.");
            return;
        }

        // From here the shop is closed, so every balance change below is outside the day's takings.
        _clock.Close();
        var day = _clock.Day;
        var settlement = DailyBills.Settle(Bills.LinesFor(day), Money.Balance, _debt);
        if (settlement.Paid > 0)
            Money.TrySpend(settlement.Paid);

        _debt = settlement.Unpaid;
        var report = new DayReport(day, _takings, settlement, _tally.Groups());
        _tally.Clear();
        _takings = 0;
        _clock.StartNextDay();
        SaveDayClose();
        _lastRaisedMinute = MinutesOfDay;
        Closed?.Invoke(report);
        TimeChanged?.Invoke(Day, _lastRaisedMinute);
    }

    // The save serializes the whole tree, so it must run after TrySpend, the debt update and StartNextDay.
    private void SaveDayClose()
    {
        if (SaveCommand?.ManualSave() != true)
            ILog.Warning("Day-close save failed or unavailable; the day is not rolled back");
    }

    /// <summary>
    ///     Records one complaint for the current day. A complaint counts whether or not the shop is open.
    /// </summary>
    public void Add(string reason) => _tally.Add(reason);

    /// <summary>
    ///     Restores a saved day: the shop is closed, the debt and complaints are set back, takings are zero.
    /// </summary>
    public void Restore(int day, int debt)
    {
        _clock.Restore(day);
        _debt = Math.Max(0, debt);
        _takings = 0;
        _tally.Clear();
        _lastBalance = Money?.Balance ?? 0;
        _lastRaisedMinute = MinutesOfDay;
        Restored?.Invoke();
        TimeChanged?.Invoke(Day, _lastRaisedMinute);
    }

    /// <summary>Writes the day and the debt; the clock and the takings are not saved.</summary>
    public void Save(NodeSave save) => DaySaveFormat.Write(save, Day, Debt);

    /// <summary>
    ///     Restores the saved day and debt. A load always lands closed at opening time, so the report is never shown
    ///     again after a reload. A save with neither entry is an older save and loads as day 1 with no debt. A save
    ///     with only one of them, or with one that cannot be read, throws <see cref="FormatException" /> before the day
    ///     changes, so the load fails and the slot keeps the entries (see <see cref="DaySaveFormat" />).
    ///     <paramref name="owner" /> names the saved node in the message about a bad save.
    /// </summary>
    public void Load(NodeSave save, string owner)
    {
        var state = DaySaveFormat.Read(save, owner);
        Restore(state.Day, state.Debt);
    }

    private void RaiseTimeIfMinuteChanged()
    {
        var minute = MinutesOfDay;
        if (minute == _lastRaisedMinute)
            return;

        _lastRaisedMinute = minute;
        TimeChanged?.Invoke(Day, minute);
    }

    // BalanceChanged carries only the new balance, so a rise is takings only while open. A spend or a rise
    // while closed is never takings, but the balance is always remembered for the next comparison.
    private void OnBalanceChanged(int balance)
    {
        if (IsOpen && balance > _lastBalance)
            _takings += balance - _lastBalance;
        _lastBalance = balance;
    }

    private void Subscribe()
    {
        if (_money != null)
            _money.BalanceChanged += OnBalanceChanged;
    }

    private void Unsubscribe()
    {
        if (_money != null)
            _money.BalanceChanged -= OnBalanceChanged;
    }
}
