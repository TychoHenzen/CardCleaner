using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>One edge of a key press as the engine event is to carry it.</summary>
public sealed record KeyEdge(Key Code, bool Pressed, KeyModifiers Modifiers, long Unicode);
