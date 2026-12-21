using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>Where the options are kept between runs.</summary>
public interface IOptionsStorage
{
    GameOptions Load();
    void Save(GameOptions options);
}

/// <summary>
///     The options screen: every control change saves the whole options value and applies it, the mouse part also to
///     the scene's <see cref="IGameSettings" /> when one is registered. Filling the controls with the stored values
///     neither saves nor applies anything, and until there is a storage a change does nothing.
/// </summary>
public interface IOptionsScreen
{
    /// <summary>Fill the controls with these values.</summary>
    event Action<GameOptions>? Shown;

    /// <summary>Apply these values to the engine.</summary>
    event Action<GameOptions>? Changed;

    void Use(IOptionsStorage storage);

    void ControlChanged(Func<GameOptions> readControls);
}

public static class OptionsScreens
{
    public static IOptionsScreen Create(IServiceResolver services) => new OptionsScreenModel(services);
}
