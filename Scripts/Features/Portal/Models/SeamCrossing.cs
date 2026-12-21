using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>Where a player who walked into the doorway comes out, and how fast they keep going.</summary>
public readonly record struct SeamCrossing(Transform3D Landing, Vector3 Velocity);
