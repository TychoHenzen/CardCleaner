using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

internal sealed class Pointer(IPointerDevice device, IFrameClock clock) : IPointer
{
    private Vector2? _position;

    public Vector2 Position => _position ?? device.ViewportSize / 2;

    public async Task<JsonNode?> Move(JsonObject args)
    {
        if (args.OptionalNumber("dx") is { } || args.OptionalNumber("dy") is { })
        {
            Relative(new Vector2((float)args.Number("dx", 0), (float)args.Number("dy", 0)));
            await clock.NextFrame();
            return AutomationJson.Of(Position);
        }

        await MoveTo(Required(args));
        return AutomationJson.Of(Position);
    }

    public void Relative(Vector2 delta) => device.Motion(Position, delta);

    public async Task MoveTo(Vector2 target)
    {
        var from = Position;
        _position = target;
        device.Motion(target, target - from);
        await clock.NextFrame();
    }

    public async Task<JsonNode?> Click(JsonObject args)
    {
        var at = Optional(args) ?? Position;
        var button = ParseButton(args.OptionalString("button") ?? "left");
        await MoveTo(at);
        await Press(button, at, args.Flag("double"), KeyModifiers.From(args));
        return new JsonObject { ["at"] = AutomationJson.Of(at), ["button"] = button.ToString() };
    }

    public async Task<JsonNode?> Wheel(JsonObject args)
    {
        var steps = (int)args.Number("steps", 1);
        var at = Optional(args) ?? Position;
        var button = steps >= 0 ? MouseButton.WheelUp : MouseButton.WheelDown;
        for (var i = 0; i < Math.Abs(steps); i++)
            await Press(button, at, false, KeyModifiers.None);
        return steps;
    }

    public async Task Press(MouseButton button, Vector2 at, bool doubleClick, KeyModifiers modifiers)
    {
        foreach (var pressed in new[] { true, false })
        {
            var mask = pressed ? (MouseButtonMask)(1 << ((int)button - 1)) : 0;
            device.Button(new ButtonEdge(button, pressed, at, doubleClick && pressed, mask, modifiers));
            await clock.NextFrame();
        }
    }

    private static MouseButton ParseButton(string name) =>
        name switch
        {
            "left" => MouseButton.Left,
            "right" => MouseButton.Right,
            "middle" => MouseButton.Middle,
            _ => throw new AutomationException($"button must be left, right or middle, not \"{name}\"")
        };

    private static Vector2? Optional(JsonObject args) =>
        args.OptionalNumber("x") is { } x && args.OptionalNumber("y") is { } y ? new Vector2((float)x, (float)y) : null;

    private static Vector2 Required(JsonObject args) =>
        Optional(args) ?? throw new AutomationException("give {dx, dy} or {x, y}");
}
