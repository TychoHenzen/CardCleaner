using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>The velocity to walk with, and whether the player is pushing a walk key hard enough to count.</summary>
public readonly record struct WalkOrder(Vector3 Velocity, bool TryingToMove);
