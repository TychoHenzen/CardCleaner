using Godot;

namespace CardCleaner.Scripts.Features.Signage;

/// <summary>One rod or post that holds a sign. It stands upright and is as long as the sign's mount.</summary>
public readonly record struct SignRod(string Name, float Radius, Vector3 Position);
