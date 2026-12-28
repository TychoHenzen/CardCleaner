using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Feeds the raw input commands' events to the engine through <c>Input.ParseInputEvent</c>.</summary>
public sealed class InputCommands : IInputPort
{
    public Key Keycode(string name) => OS.FindKeycodeFromString(name);

    public string KeyName(Key code) => OS.GetKeycodeString(code);

    public bool HasAction(string name) => InputMap.HasAction(name);

    public void Send(KeyEdge key) =>
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = key.Code, PhysicalKeycode = key.Code, Pressed = key.Pressed, Unicode = key.Unicode,
            ShiftPressed = key.Modifiers.Shift, CtrlPressed = key.Modifiers.Ctrl, AltPressed = key.Modifiers.Alt
        });

    public void SendAction(string name, bool pressed, float strength) =>
        Input.ParseInputEvent(new InputEventAction { Action = name, Pressed = pressed, Strength = strength });
}
