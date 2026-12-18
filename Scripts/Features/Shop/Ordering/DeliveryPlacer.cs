using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Numerics;
using CardCleaner.Scripts.Features.Shop.Furniture;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     Where an item goes in a delivery area: the first free ground cell it fits, else the lowest stack that holds up
///     its whole footprint. Plain values in, a <see cref="Placement" /> out.
/// </summary>
public static class DeliveryPlacer
{
    /// <summary>
    ///     Offset of slot <paramref name="index" /> in a grid of <paramref name="columns" /> by
    ///     <paramref name="rows" /> cells centred on the marker, filled row by row.
    /// </summary>
    public static Vector3 GridOffset(int index, int columns, int rows, Vector2 cellSize)
    {
        var column = index % columns;
        var row = index / columns;
        return new Vector3(
            (column - (columns - 1) / 2f) * cellSize.X,
            0f,
            (row - (rows - 1) / 2f) * cellSize.Y);
    }

    /// <summary>
    ///     The first free ground slot the item fits on, otherwise the lowest stack it fits on under the area's maximum
    ///     stack height. Null when no slot is left.
    /// </summary>
    /// <param name="area">The area to place in.</param>
    /// <param name="stackTop">The stack top of each cell, as <see cref="DeliveryOccupants.Absorb" /> raised it.</param>
    /// <param name="local">The item's footprint boxes in its own space, its origin at its feet.</param>
    /// <param name="occupants">What the area's cells already hold.</param>
    public static Placement? FindPlacement(
        DeliveryArea area, float[] stackTop, IReadOnlyList<Aabb> local, IReadOnlyList<DeliveryOccupant> occupants)
    {
        var localBounds = Union(local);
        for (var slot = 0; slot < area.SlotCount; slot++)
        {
            if (stackTop[slot] <= 0f && DeliveryFit.Fits(area, local, localBounds, area.SlotOffset(slot), occupants))
                return new Placement(slot, 0f);
        }

        var height = CoreMath.Max(localBounds.End.Y, DeliveryTuning.MinItemHeight);
        var stacked = Enumerable.Range(0, area.SlotCount).Where(s => stackTop[s] > 0f).OrderBy(s => stackTop[s]);
        foreach (var slot in stacked)
        {
            var lift = stackTop[slot] + DeliveryTuning.StackGap;
            if (lift + height > area.MaxStackHeight)
                return null;
            var offset = area.SlotOffset(slot) + Vector3.Up * lift;
            if (DeliveryFit.Supported(area, local, offset, stackTop[slot], occupants)
                && DeliveryFit.Fits(area, local, localBounds, offset, occupants))
                return new Placement(slot, lift);
        }

        return null;
    }

    /// <summary>
    ///     The world box over every cell, from the marker's ground up to the area's maximum stack height.
    /// </summary>
    public static Aabb CellsBounds(DeliveryArea area)
    {
        var size = new Vector3(area.CellSize.X, area.MaxStackHeight, area.CellSize.Y);
        var corner = new Vector3(area.CellSize.X / 2f, 0f, area.CellSize.Y / 2f);
        return Union(Enumerable.Range(0, area.SlotCount)
            .Select(slot => new Aabb(area.Origin + area.SlotOffset(slot) - corner, size)));
    }

    /// <summary>The smallest box holding every box given, or a zero box at the origin when there are none.</summary>
    public static Aabb Union(IEnumerable<Aabb> boxes)
    {
        Aabb? bounds = null;
        foreach (var box in boxes)
            bounds = bounds.HasValue ? bounds.Value.Merge(box) : box;
        return bounds ?? new Aabb(Vector3.Zero, Vector3.Zero);
    }

    /// <summary>
    ///     Where an item placed in <paramref name="slotOffset" /> with <paramref name="lift" /> stands, in the world.
    /// </summary>
    public static Vector3 WorldPosition(Vector3 origin, Vector3 slotOffset, float lift) =>
        origin + slotOffset + Vector3.Up * lift;
}
