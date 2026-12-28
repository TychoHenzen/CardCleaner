using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Feeds the automation mouse's events (<see cref="IPointer" />) to the engine.</summary>
public sealed class VirtualPointer(Node host) : IPointerDevice
{
    public Vector2 ViewportSize => host.GetTree().Root.GetVisibleRect().Size;

    public void Motion(Vector2 position, Vector2 relative) =>
        Input.ParseInputEvent(new InputEventMouseMotion
            { Position = position, GlobalPosition = position, Relative = relative, ScreenRelative = relative });

    public void Button(ButtonEdge edge) =>
        Input.ParseInputEvent(new InputEventMouseButton
        {
            ButtonIndex = edge.Button, Pressed = edge.Pressed, Position = edge.At, GlobalPosition = edge.At,
            DoubleClick = edge.DoubleClick, Factor = 1f, ButtonMask = edge.Mask,
            ShiftPressed = edge.Modifiers.Shift, CtrlPressed = edge.Modifiers.Ctrl, AltPressed = edge.Modifiers.Alt
        });
}
