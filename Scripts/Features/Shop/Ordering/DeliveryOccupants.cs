using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>Reads what an item already on the cells holds up.</summary>
public static class DeliveryOccupants
{
    /// <summary>
    ///     Raises the stack top of every cell that one of the occupant's shapes touches, and describes the occupant for
    ///     the incoming-shape check. Returns null when it touches no cell any more. A shape whose top is below the
    ///     marker's ground (see <see cref="DeliveryTuning.BelowAreaTolerance" />) is outside the area, so it touches no
    ///     cell however its footprint lines up: a delivered item that fell through the floor holds nothing.
    /// </summary>
    /// <param name="area">The area whose cells the occupant may touch.</param>
    /// <param name="shapes">The occupant's footprint boxes in world space.</param>
    /// <param name="feetY">The occupant's origin height in world space.</param>
    /// <param name="stackTop">The stack top of each cell, raised in place.</param>
    public static DeliveryOccupant? Absorb(DeliveryArea area, IReadOnlyList<Aabb> shapes, float feetY, float[] stackTop)
    {
        var touchesAnyCell = false;
        foreach (var box in shapes)
        {
            if (box.End.Y < area.Origin.Y - DeliveryTuning.BelowAreaTolerance)
                continue;

            var footprint = new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z);
            var top = CoreMath.Max(box.End.Y - area.Origin.Y, DeliveryTuning.MinItemHeight);
            for (var slot = 0; slot < stackTop.Length; slot++)
            {
                if (!TouchesCell(footprint, area.Origin + area.SlotOffset(slot), area.CellSize))
                    continue;
                stackTop[slot] = CoreMath.Max(stackTop[slot], top);
                touchesAnyCell = true;
            }
        }

        if (!touchesAnyCell)
            return null;

        // ASSUMPTION: the occupant's height range is taken from its footprint shapes only, so a trigger that does not
        // count toward the footprint, or a shape in NoFootprintGroup, does not raise the item for the height check
        // either.
        var lowest = ItemBottom(shapes, feetY) - area.Origin.Y;
        var highest = shapes.Max(box => box.End.Y) - area.Origin.Y;
        return new DeliveryOccupant(shapes, lowest, highest);
    }

    /// <summary>
    ///     The lowest point of an item, never below its feet. An item with no shapes has its feet as bottom.
    /// </summary>
    // ASSUMPTION: an item rests on its origin (FindPlacement takes the origin to be its feet), so shape bounds below
    // the origin are no real reach downward. The workshop conveyor's tilted belt has such bounds; counting them would
    // put a stacked conveyor's lowest point under the top it rests on and refuse a free stack. Delivered items are read
    // the same way, so an item's reach below its feet is the same once placed as it was while arriving.
    public static float ItemBottom(IEnumerable<Aabb> shapes, float feetY) =>
        CoreMath.Max(shapes.Select(box => box.Position.Y).DefaultIfEmpty(feetY).Min(), feetY);

    /// <summary>
    ///     Whether a footprint, seen from above, overlaps the slot cell centred on <paramref name="cellCentre" />.
    /// </summary>
    public static bool TouchesCell(Rect2 footprint, Vector3 cellCentre, Vector2 cellSize)
    {
        var left = cellCentre.X - cellSize.X / 2f;
        var back = cellCentre.Z - cellSize.Y / 2f;
        return footprint.Position.X < left + cellSize.X && footprint.End.X > left
               && footprint.Position.Y < back + cellSize.Y && footprint.End.Y > back;
    }
}
