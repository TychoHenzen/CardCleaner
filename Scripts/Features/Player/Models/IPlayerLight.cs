using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     The player's spotlight as the game settings describe it: off, blacklight or flashlight, and how bright.
/// </summary>
public interface IPlayerLight
{
    /// <summary>Raised when the spotlight has to be painted again.</summary>
    event Action? Changed;

    /// <summary>What the spotlight shows now, or null before the settings are known.</summary>
    LightLook? Look { get; }

    void UseSettings(IGameSettings settings);

    /// <summary>Steps off, blacklight, flashlight and off again.</summary>
    void Cycle();

    void Brighter();

    void Dimmer();
}
