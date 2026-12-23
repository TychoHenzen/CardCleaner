using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What a state reply reads from the running game.</summary>
public sealed record SessionState(
    string? ScenePath,
    bool Paused,
    string MouseMode,
    Vector2I Window,
    JsonNode? Focus,
    JsonNode? Hovered,
    Vector3? Player,
    ViewReading? View);
