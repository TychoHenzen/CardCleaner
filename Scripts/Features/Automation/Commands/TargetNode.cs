using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>A node a command named: its class, and its position when it is a Node3D.</summary>
public sealed record TargetNode(string Type, Vector3? Position);
