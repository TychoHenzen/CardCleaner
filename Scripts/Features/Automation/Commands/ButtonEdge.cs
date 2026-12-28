using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>One press or release of a mouse button as the engine event is to carry it.</summary>
public sealed record ButtonEdge(
    MouseButton Button,
    bool Pressed,
    Vector2 At,
    bool DoubleClick,
    MouseButtonMask Mask,
    KeyModifiers Modifiers);
