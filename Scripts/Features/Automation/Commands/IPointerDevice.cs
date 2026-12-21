using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the automation mouse makes.</summary>
public interface IPointerDevice
{
    Vector2 ViewportSize { get; }
    void Motion(Vector2 position, Vector2 relative);
    void Button(ButtonEdge edge);
}
