using System;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>A delivery area as the placement rules read it: plain values taken from the marker.</summary>
/// <param name="Origin">The marker's world position, at the ground of the cells.</param>
/// <param name="SlotCount">How many slots the area has.</param>
/// <param name="SlotOffset">Offset of a slot's centre from the marker.</param>
/// <param name="CellSize">Width (X) and depth (Z) of one slot's cell.</param>
/// <param name="MaxStackHeight">Clearance above the marker that stacked deliveries must stay under.</param>
/// <param name="FloorClearance">Floor area, as offsets from the marker, every shape must stay inside. Empty is no limit.</param>
public readonly record struct DeliveryArea(
    Vector3 Origin,
    int SlotCount,
    Func<int, Vector3> SlotOffset,
    Vector2 CellSize,
    float MaxStackHeight,
    Rect2 FloorClearance);
