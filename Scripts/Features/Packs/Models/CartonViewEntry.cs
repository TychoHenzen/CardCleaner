using Godot;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     One thing a cardboard box shows: a still copy of a booster pack or booster box (<paramref name="ScenePath" />
///     names its scene), or, when the path is null, a block of cards of the given <paramref name="Size" />. The
///     <paramref name="Pose" /> is in the box's frame.
/// </summary>
public readonly record struct CartonViewEntry(string? ScenePath, Transform3D Pose, Vector3 Size);
