using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Menu.Models;

internal sealed class OptionsScreenModel(IServiceResolver services) : IOptionsScreen
{
    private IOptionsStorage? _storage;
    private bool _loading;

    public event Action<GameOptions>? Shown;

    public event Action<GameOptions>? Changed;

    public void Use(IOptionsStorage storage)
    {
        _storage = storage;
        var options = storage.Load();
        _loading = true;
        Shown?.Invoke(options);
        _loading = false;
    }

    public void ControlChanged(Func<GameOptions> readControls)
    {
        if (_loading || _storage == null)
            return;

        var options = readControls().Clamped();
        _storage.Save(options);
        Changed?.Invoke(options);
        if (services.Has<IGameSettings>())
            MouseOptions.Apply(options, services.Get<IGameSettings>());
    }
}
