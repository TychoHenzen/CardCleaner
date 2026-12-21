using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     A node the UI commands read. <see cref="Text" /> is null for a control that shows none, and
///     <see cref="Viewport" /> is null for one drawn in the root window.
/// </summary>
public sealed record UiControl(string Path, string Type, string? Text, Rect2 Rect, bool IsButton, bool Disabled,
    string? Viewport);

/// <summary>The engine calls the UI commands make.</summary>
public interface IUiPort
{
    /// <summary>Every control of the tree that is visible.</summary>
    IReadOnlyList<UiControl> VisibleControls();

    /// <summary>The node at a path, or null; not a button unless it is one.</summary>
    UiControl? At(string path);

    /// <summary>Sends the button at <paramref name="path" /> its pressed signal.</summary>
    void SignalPressed(string path);
}

/// <summary>The controls a player can see and read, and pressing one of them by its text.</summary>
public static class UiCommandSet
{
    public static void Register(ICommandTable table, IFrameClock clock, IUiPort ui, IPointer mouse)
    {
        table.Add(new AutomationCommand("ui", "{all?: bool} -> visible buttons, labels and text fields with rects",
            args => Task.FromResult<JsonNode?>(Describe(ui, args.Flag("all")))));
        table.Add(new AutomationCommand("press",
            "{text | node} clicks a visible button at its centre (signal \"pressed\" inside a SubViewport)",
            args => Press(clock, ui, mouse, args)));
    }

    private static JsonArray Describe(IUiPort ui, bool all)
    {
        var list = new JsonArray();
        foreach (var control in ui.VisibleControls().Where(c => all || c.Text != null))
            list.Add(Entry(control));
        return list;
    }

    private static JsonObject Entry(UiControl control)
    {
        var entry = new JsonObject
        {
            ["node"] = control.Path,
            ["type"] = control.Type,
            ["text"] = control.Text,
            ["rect"] = AutomationJson.Of(control.Rect)
        };
        if (control.Disabled)
            entry["disabled"] = true;
        if (control.Viewport != null)
            entry["viewport"] = control.Viewport;
        return entry;
    }

    private static async Task<JsonNode?> Press(IFrameClock clock, IUiPort ui, IPointer mouse, JsonObject args)
    {
        // Read before pressing: a press that changes the scene (New game, Quit to menu) frees the button.
        var button = Find(ui, args);
        if (button.Disabled)
            throw new AutomationException($"{button.Path} is disabled");
        if (button.Viewport == null)
        {
            var centre = button.Rect.GetCenter();
            await mouse.MoveTo(centre);
            await mouse.Press(MouseButton.Left, centre, false, KeyModifiers.None);
            return new JsonObject { ["clicked"] = button.Path, ["at"] = AutomationJson.Of(centre) };
        }

        // A button drawn into a SubViewport (the shop PC screen) is reached through the 3D screen in a real run;
        // pressing it directly keeps this command independent of where that screen is.
        ui.SignalPressed(button.Path);
        await clock.NextFrame();
        return new JsonObject { ["pressed"] = button.Path, ["via"] = "signal" };
    }

    private static UiControl Find(IUiPort ui, JsonObject args)
    {
        if (args.OptionalString("node") is { } path)
        {
            var node = ui.At(path) ?? throw new AutomationException($"no node at {path}");
            return node.IsButton ? node : throw new AutomationException($"{path} is not a button");
        }

        var text = args.RequiredString("text");
        var matches = ui.VisibleControls()
            .Where(c => c.IsButton && string.Equals(c.Text?.Trim(), text, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return matches.Count switch
        {
            0 => throw new AutomationException($"no visible button reads \"{text}\""),
            1 => matches[0],
            _ => throw new AutomationException($"{matches.Count} buttons read \"{text}\": "
                                               + string.Join(", ", matches.Select(m => m.Path)))
        };
    }
}
