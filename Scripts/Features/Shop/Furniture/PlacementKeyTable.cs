using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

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
