using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Builds the Bills app's page from <see cref="BillsSheet" />. It refreshes when the shop opens, closes or is
///     restored while attached, never on the clock, because each refresh makes the app rebuild its rows.
/// </summary>
public sealed class BillsPresenter : IBillsPresenter
{
    private IShopDayService? _dayService;
    private bool _attached = true;

    public IDailyBillBook? Bills { get; set; }

    public IShopDayService? DayService
    {
        get => _dayService;
        set
        {
            Unsubscribe();
            _dayService = value;
            Subscribe();
        }
    }

    public string Title { get; private set; } = "";

    public IReadOnlyList<(string Name, string Amount)> Rows { get; private set; } = [];

    public string EmptyText { get; private set; } = "";

    public string TotalText { get; private set; } = "";

    public event Action? Changed;

    public void Resolve(IServiceResolver services)
    {
        services.Get<IDailyBillBook>(bills => Bills ??= bills);
        services.Get<IShopDayService>(days => DayService ??= days);
    }

    public void Refresh()
    {
        if (Bills == null || _dayService == null)
            return;

        var day = _dayService.Day;
        var lines = Bills.LinesFor(day);
        Title = BillsSheet.Title(day);
        Rows = BillsSheet.Rows(lines);
        EmptyText = BillsSheet.Empty(lines);
        TotalText = BillsSheet.Total(lines, Bills.TotalFor(day));
        Changed?.Invoke();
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
        if (!_attached || _dayService == null)
            return;
        _dayService.Opened += Refresh;
        _dayService.Restored += Refresh;
        _dayService.Closed += OnClosed;
    }

    private void Unsubscribe()
    {
        if (_dayService == null)
            return;
        _dayService.Opened -= Refresh;
        _dayService.Restored -= Refresh;
        _dayService.Closed -= OnClosed;
    }

    private void OnClosed(DayReport report) => Refresh();
}
