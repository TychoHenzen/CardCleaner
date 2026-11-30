using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Keeps the shop sign's state current. It listens for the shop opening, closing and being restored while
///     attached; the clock never changes what the sign shows, so it ignores the time.
/// </summary>
public sealed class ShopSignPresenter : IShopSignPresenter
{
    private IShopDayService? _dayService;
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

    public bool IsOpen => _dayService is { IsOpen: true };

    public string BoardText => ShopSignRules.Board(IsOpen);

    public Color BoardColour => ShopSignRules.Colour(IsOpen);

    public string Prompt => ShopSignRules.Prompt(IsOpen);

    public event Action? Changed;

    public void Resolve(IServiceResolver services) =>
        services.Get<IShopDayService>(service => DayService ??= service);

    public void Interact()
    {
        if (_dayService != null)
            ShopSignRules.Toggle(_dayService);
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
        _dayService.Opened += RaiseChanged;
        _dayService.Closed += OnClosed;
        _dayService.Restored += RaiseChanged;
    }

    private void Unsubscribe()
    {
        if (_dayService == null)
            return;
        _dayService.Opened -= RaiseChanged;
        _dayService.Closed -= OnClosed;
        _dayService.Restored -= RaiseChanged;
    }

    private void RaiseChanged() => Changed?.Invoke();

    private void OnClosed(DayReport report) => Changed?.Invoke();
}
