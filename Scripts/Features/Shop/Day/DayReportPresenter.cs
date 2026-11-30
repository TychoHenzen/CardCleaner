using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Shows the day's report when the shop closes and holds the cursor, as its own claimant, until the player
///     continues. The report's lines come from <see cref="DayReportSheet" />.
/// </summary>
public sealed class DayReportPresenter : IDayReportPresenter
{
    private IShopDayService? _dayService;
    private DayReport? _report;
    private bool _attached = true;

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

    public ICursorOwner? Cursor { get; set; }

    public bool IsShown { get; private set; }

    public string Title => _report == null ? "" : DayReportSheet.Title(_report);

    public IReadOnlyList<(string Label, string Value)> Figures =>
        _report == null ? [] : DayReportSheet.Figures(_report);

    public IReadOnlyList<string> Complaints => _report == null ? [] : DayReportSheet.Complaints(_report);

    public event Action? Showing;

    public event Action? Released;

    public void Resolve(IServiceResolver services)
    {
        services.Get<IShopDayService>(service => DayService ??= service);
        services.Get<ICursorOwner>(cursor => Cursor ??= cursor);
    }

    public void Show(DayReport report)
    {
        _report = report;
        IsShown = true;
        Showing?.Invoke();
        Cursor?.Claim(this);
    }

    public void Dismiss()
    {
        if (!IsShown)
            return;
        IsShown = false;
        Release();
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
        if (IsShown)
            Release();
    }

    private void Release()
    {
        Cursor?.Release(this);
        Released?.Invoke();
    }

    private void Subscribe()
    {
        if (_attached && _dayService != null)
            _dayService.Closed += Show;
    }

    private void Unsubscribe()
    {
        if (_dayService != null)
            _dayService.Closed -= Show;
    }
}
