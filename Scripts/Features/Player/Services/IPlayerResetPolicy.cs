using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Services;

/// <summary>
///     What the player reset decides: the cooldown, and where to send the player. The service node finds the
///     controller and moves it.
/// </summary>
public interface IPlayerResetPolicy
{
    bool IsOnCooldown { get; }

    /// <summary>
    ///     The position to send the player to, or null when the reset must not happen (on cooldown, no player, no
    ///     tracker, or no position known). <paramref name="findPlayer" /> runs only after the cooldown check and
    ///     returns whether a player controller exists.
    /// </summary>
    Vector3? Plan(Func<bool> findPlayer, ISafePositionTracker? tracker);

    /// <summary>Records that the player was moved to <paramref name="position" />, which starts the cooldown.</summary>
    void Started(Vector3 position);

    /// <summary>Counts the cooldown down by the elapsed seconds.</summary>
    void Tick(float seconds);
}
