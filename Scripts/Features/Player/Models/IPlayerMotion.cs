using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     Decides how the player moves: walking and jumping, mouse look, the safe positions remembered on the way and
///     the reset of a player who fell out of the world or is stuck. It never touches the engine: the player node reads
///     the input and the body, asks this, and carries the answer out.
/// </summary>
public interface IPlayerMotion
{
    /// <summary>
    ///     False while a modal UI (for example the shop PC) owns the mouse and keyboard. Movement input, mouse look and
    ///     jumping are ignored; gravity still applies.
    /// </summary>
    bool ControlEnabled { get; set; }

    /// <summary>How far the head looks up or down, in degrees.</summary>
    float PitchDegrees { get; set; }

    /// <summary>How many times the player has been teleported by a reset.</summary>
    int ResetCount { get; }

    void UseSettings(IGameSettings settings);

    /// <summary>Records <paramref name="spawn" /> as the spawn and as the first safe position.</summary>
    void UseSafePositions(ISafePositionTracker tracker, Vector3 spawn);

    void UseResetService(IPlayerResetService resetService);

    /// <summary>The action, run only while the player has control.</summary>
    Action WhenControlled(Action action);

    /// <summary>The turn a mouse move makes, or null when it is ignored.</summary>
    LookTurn? Look(Vector2 mouseDelta);

    /// <summary>The velocity for this step, or null before the settings are known.</summary>
    WalkOrder? Walk(in WalkInput input);

    /// <summary>Remembers where the player stands, once a second of standing on the floor.</summary>
    void RecordSafePosition(Vector3 position, bool onFloor, float delta);

    /// <summary>Puts a player who fell out of the world back on safe ground.</summary>
    void CheckFall(Vector3 position);

    /// <summary>Puts a player who keeps pushing a walk key without going anywhere back on safe ground.</summary>
    void CheckStuck(Vector3 position, float delta, bool tryingToMove);

    /// <summary>The player asked to be reset.</summary>
    void RequestReset();

    /// <summary>The player was put at <paramref name="position" /> by a reset, not by walking.</summary>
    void Teleported(Vector3 position);
}
