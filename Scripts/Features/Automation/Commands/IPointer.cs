using System.Text.Json.Nodes;
using System.Threading.Tasks;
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

/// <summary>The engine calls the automation mouse makes.</summary>
public interface IPointerDevice
{
    Vector2 ViewportSize { get; }
    void Motion(Vector2 position, Vector2 relative);
    void Button(ButtonEdge edge);
}

/// <summary>
///     The automation run's mouse. There is no real pointer on the hidden desktop, so this keeps the position the last
///     event reported and builds every motion and button event from it.
/// </summary>
public interface IPointer
{
    /// <summary>Where the pointer is; the viewport centre until something moves it.</summary>
    Vector2 Position { get; }

    Task<JsonNode?> Move(JsonObject args);

    /// <summary>Sends one relative motion, as mouse look reads it, without moving the pointer.</summary>
    void Relative(Vector2 delta);

    Task MoveTo(Vector2 target);

    Task<JsonNode?> Click(JsonObject args);

    Task<JsonNode?> Wheel(JsonObject args);

    /// <summary>A press and a release a frame apart, the way the engine reports a real click.</summary>
    Task Press(MouseButton button, Vector2 at, bool doubleClick, KeyModifiers modifiers);
}

public static class Pointers
{
    public static IPointer Create(IPointerDevice device, IFrameClock clock) => new Pointer(device, clock);
}
