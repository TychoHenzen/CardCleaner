using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>One edge of a key press as the engine event is to carry it.</summary>
public sealed record KeyEdge(Key Code, bool Pressed, KeyModifiers Modifiers, long Unicode);

/// <summary>The Shift, Ctrl and Alt a command asks to hold.</summary>
public sealed record KeyModifiers(bool Shift, bool Ctrl, bool Alt)
{
    public static readonly KeyModifiers None = new(false, false, false);

    public static KeyModifiers From(JsonObject? args) =>
        args == null ? None : new KeyModifiers(args.Flag("shift"), args.Flag("ctrl"), args.Flag("alt"));
}

/// <summary>The engine calls the raw input commands make.</summary>
public interface IInputPort
{
    Key Keycode(string name);
    string KeyName(Key code);
    bool HasAction(string name);
    void Send(KeyEdge key);
    void SendAction(string name, bool pressed, float strength);
}

/// <summary>
///     Raw input: every command builds the same InputEvent a real device would and feeds it through the engine's input,
///     so the game's own handlers, actions and GUI routing all run.
/// </summary>
public static class InputCommandSet
{
    private const int DefaultHoldFrames = 2;

    public static void Register(ICommandTable table, IFrameClock clock, IInputPort input, IPointer mouse)
    {
        table.Add(new AutomationCommand("key",
            "{key: \"E\"|\"Escape\"|\"Space\"..., mode?: tap|down|up, frames?: n held for tap, shift?, ctrl?, alt?}",
            args => TapKey(clock, input, args)));
        table.Add(new AutomationCommand("action", "{name: input action, mode?: tap|down|up, frames?: n}",
            args => TapAction(clock, input, args)));
        table.Add(new AutomationCommand("type", "{text} types each character as a key press with its unicode",
            args => TypeText(clock, input, args)));
        table.Add(new AutomationCommand("mouse_move",
            "{dx, dy} relative motion (mouse look), or {x, y} moves the pointer to a viewport position",
            mouse.Move));
        table.Add(new AutomationCommand("click",
            "{x?, y?, button?: left|right|middle, double?, shift?, ctrl?, alt?} presses and releases at a position "
            + "(default: pointer) with those keys held",
            mouse.Click));
        table.Add(new AutomationCommand("wheel", "{steps: +up / -down, x?, y?} one press and release per step",
            mouse.Wheel));
    }

    private static async Task<JsonNode?> TapKey(IFrameClock clock, IInputPort input, JsonObject args)
    {
        var name = args.RequiredString("key");
        var keycode = input.Keycode(name);
        if (keycode == Key.None)
            throw new AutomationException($"unknown key \"{name}\"");
        var mode = args.OptionalString("mode") ?? "tap";
        await Press(clock, mode, (int)args.Number("frames", DefaultHoldFrames),
            pressed => input.Send(EdgeFor(input, keycode, pressed, args)));
        return new JsonObject { ["key"] = input.KeyName(keycode), ["mode"] = mode };
    }

    private static async Task<JsonNode?> TapAction(IFrameClock clock, IInputPort input, JsonObject args)
    {
        var name = args.RequiredString("name");
        if (!input.HasAction(name))
            throw new AutomationException($"no input action \"{name}\"");
        var mode = args.OptionalString("mode") ?? "tap";
        await Press(clock, mode, (int)args.Number("frames", DefaultHoldFrames),
            pressed => input.SendAction(name, pressed, pressed ? 1f : 0f));
        return new JsonObject { ["action"] = name, ["mode"] = mode };
    }

    private static async Task<JsonNode?> TypeText(IFrameClock clock, IInputPort input, JsonObject args)
    {
        var text = args.RequiredString("text");
        foreach (var c in text)
        {
            var keycode = char.IsAsciiLetter(c) ? (Key)char.ToUpperInvariant(c) : (Key)c;
            foreach (var pressed in new[] { true, false })
            {
                input.Send(new KeyEdge(keycode, pressed, KeyModifiers.None, c));
                await clock.NextFrame();
            }
        }

        return text.Length;
    }

    /// <summary>tap = down, hold for <paramref name="frames" />, up; down and up send one edge.</summary>
    private static async Task Press(IFrameClock clock, string mode, int frames, Action<bool> send)
    {
        if (mode is not ("tap" or "down" or "up"))
            throw new AutomationException($"mode must be tap, down or up, not \"{mode}\"");
        if (mode != "up")
            send(true);
        if (mode == "tap")
            await FrameWaits.Frames(clock, Math.Max(1, frames));
        if (mode != "down")
            send(false);
        await clock.NextFrame();
    }

    // A pressed key with a one-character name types it, in the case Shift asks for.
    private static KeyEdge EdgeFor(IInputPort input, Key keycode, bool pressed, JsonObject args)
    {
        var modifiers = KeyModifiers.From(args);
        var label = input.KeyName(keycode);
        long unicode = 0;
        if (pressed && label.Length == 1)
            unicode = modifiers.Shift ? char.ToUpperInvariant(label[0]) : char.ToLowerInvariant(label[0]);
        return new KeyEdge(keycode, pressed, modifiers, unicode);
    }
}
