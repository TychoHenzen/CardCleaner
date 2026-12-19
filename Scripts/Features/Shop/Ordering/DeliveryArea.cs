using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>A delivery area as the placement rules read it: plain values taken from the marker.</summary>
/// <param name="Origin">The marker's world position, at the ground of the cells.</param>
/// <param name="Columns">How many cells the grid has along X.</param>
/// <param name="Rows">How many cells the grid has along Z.</param>
/// <param name="CellSize">Width (X) and depth (Z) of one slot's cell.</param>
/// <param name="MaxStackHeight">Clearance above the marker that stacked deliveries must stay under.</param>
/// <param name="FloorClearance">Floor area, as marker offsets, that every shape stays inside. Empty: no limit.</param>
public readonly record struct DeliveryArea(
    Vector3 Origin,
    int Columns,
    int Rows,
    Vector2 CellSize,
    float MaxStackHeight,
    Rect2 FloorClearance)
{
    /// <summary>How many slots the area has.</summary>
    public int SlotCount => Columns * Rows;

    /// <summary>Offset of slot <paramref name="index" />'s centre from the marker.</summary>
    public Vector3 SlotOffset(int index) => DeliveryPlacer.GridOffset(index, Columns, Rows, CellSize);
}
