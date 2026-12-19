using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>What a placement key asks for.</summary>
internal enum PlacementCommand
{
    Rotate,
    Confirm,
    Cancel,
    PickUp,
    Pack
}

/// <summary>One placement key: the action's name in the input service, its default key and what it asks for.</summary>
internal readonly record struct PlacementBinding(string Action, Key Key, PlacementCommand Command);

/// <summary>The keys of furniture placement.</summary>
internal static class PlacementKeyTable
{
    public static IReadOnlyList<PlacementBinding> All { get; } =
    [
        new("furniture_rotate", Key.T, PlacementCommand.Rotate),
        new("furniture_confirm", Key.E, PlacementCommand.Confirm),
        new("furniture_cancel", Key.C, PlacementCommand.Cancel),
        new("furniture_pickup", Key.G, PlacementCommand.PickUp),
        new("furniture_pack", Key.B, PlacementCommand.Pack),
    ];
}
