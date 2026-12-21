using Godot;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>What an opening part (a box's flap, a booster's tear strip) is set to, as one value.</summary>
public readonly record struct OpeningPartMotion(
    Vector3 RotationDegrees, Vector3 Offset, float StartAt, float EndAt, bool VanishWhenOpen);
