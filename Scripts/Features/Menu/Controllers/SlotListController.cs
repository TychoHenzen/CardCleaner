using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Controllers;

/// <summary>
///     Draws the rows of <see cref="SaveSlotRows" />, each with a label, a Load button and a Delete button. The menu
///     handles both requests.
/// </summary>
public partial class SlotListController : VBoxContainer
{
    public event Action<SaveSlotInfo>? LoadRequested;

    public event Action<SaveSlotInfo>? DeleteRequested;

    /// <summary>Replaces the rows with one row per slot, in the order given.</summary>
    public void Show(IReadOnlyList<SaveSlotInfo> slots)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.Free();
        }

        foreach (var row in SaveSlotRows.For(slots))
            AddChild(BuildRow(row));
    }

    private HBoxContainer BuildRow(SaveSlotRow slot)
    {
        var row = new HBoxContainer { Name = slot.Name };

        var label = new Label
        {
            Name = "Label",
            Text = slot.Text,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        var load = new Button { Name = "Load", Text = "Load", Disabled = !slot.CanLoad };
        load.Pressed += () => LoadRequested?.Invoke(slot.Slot);

        var delete = new Button { Name = "Delete", Text = "Delete" };
        delete.Pressed += () => DeleteRequested?.Invoke(slot.Slot);

        row.AddChild(label);
        row.AddChild(load);
        row.AddChild(delete);
        return row;
    }
}
