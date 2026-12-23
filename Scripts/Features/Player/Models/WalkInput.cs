using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     What the player's body reads in one physics step: the strength of the four walk actions, the jump key, the
///     floor, which way the body faces, how fast it moves, the gravity and the length of the step.
/// </summary>
public readonly record struct WalkInput(
    float Left,
    float Right,
    float Up,
    float Down,
    bool JumpPressed,
    bool OnFloor,
    Basis Facing,
    Vector3 Velocity,
    float Gravity,
    float Delta);
