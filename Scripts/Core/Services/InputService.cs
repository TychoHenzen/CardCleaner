using System;
using Godot;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>
///     Flexible input service supporting action registration and key remapping.
///     Components can register their own input actions without modifying this service. The node turns engine events
///     into plain values and hands them to its <see cref="IInputRouter" />, which holds every decision.
/// </summary>
public partial class InputService : Node, IInputService
{
    private readonly IInputRouter _router = InputRouters.Create();

    public event Action<Vector2> MouseMoved
    {
        add => _router.MouseMoved += value;
        remove => _router.MouseMoved -= value;
    }

    public event Action<MouseButton, bool> MouseButtonChanged
    {
        add => _router.MouseButtonChanged += value;
        remove => _router.MouseButtonChanged -= value;
    }

    public event Action<Key, bool> KeyChanged
    {
        add => _router.KeyChanged += value;
        remove => _router.KeyChanged -= value;
    }

    public Vector2 MovementInput => _router.MovementInput;

    public bool ActionsSuspended
    {
        get => _router.ActionsSuspended;
        set => _router.ActionsSuspended = value;
    }

    public void RegisterAction(object owner, string actionName, Key key, Action callback) =>
        _router.RegisterAction(owner, actionName, key, callback);

    public void RegisterAction(object owner, string actionName, MouseButton button, Action<MouseActionArgs> callback) =>
        _router.RegisterAction(owner, actionName, button, callback);

    public void UnregisterAction(object owner, string actionName) => _router.UnregisterAction(owner, actionName);

    public void UnregisterAllActions(object owner) => _router.UnregisterAllActions(owner);

    public void RemapAction(string actionName, Key newKey) => _router.RemapAction(actionName, newKey);

    public void RemapAction(string actionName, MouseButton newButton) => _router.RemapAction(actionName, newButton);

    public Key GetKeyForAction(string actionName) => _router.GetKeyForAction(actionName);

    public MouseButton? GetMouseButtonForAction(string actionName) => _router.GetMouseButtonForAction(actionName);

    public bool IsActionPressed(string actionName) => _router.IsActionPressed(actionName);

    public bool IsActionJustPressed(string actionName) => _router.IsActionJustPressed(actionName);

    public bool IsActionJustReleased(string actionName) => _router.IsActionJustReleased(actionName);

    public override void _Ready()
    {
        SetProcessInput(true);
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseMotion motion:
                _router.MouseMotion(motion.Relative);
                break;

            case InputEventMouseButton mouse:
                _router.MouseButtonEvent(mouse.ButtonIndex, mouse.Pressed, mouse.ShiftPressed);
                break;

            case InputEventKey { Echo: false } key:
                _router.KeyEvent(key.Keycode, key.Pressed);
                break;
        }
    }

    public override void _Process(double delta)
    {
        _router.Tick(new Vector2(
            Input.GetActionStrength("ui_right") - Input.GetActionStrength("ui_left"),
            Input.GetActionStrength("ui_down") - Input.GetActionStrength("ui_up")));
    }
}
