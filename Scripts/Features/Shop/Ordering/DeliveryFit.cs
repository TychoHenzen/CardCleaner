using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>Whether an item may stand at a place in a delivery area, and whether a stack holds it up.</summary>
public static class DeliveryFit
{
    /// <summary>
    ///     Whether an item with the given local shapes can stand at <paramref name="offset" /> from the marker. It is
    ///     refused when one of its shapes leaves the floor clearance (when one is set), or overlaps, seen from above, a
    ///     shape of an occupant whose height range overlaps the item's own. Heights are compared for each item as a
    ///     whole, not shape by shape, and no item's range, incoming or delivered, starts below its feet.
    /// </summary>
    public static bool Fits(
        DeliveryArea area, IReadOnlyList<Aabb> localShapes, Aabb localBounds, Vector3 offset,
        IReadOnlyList<DeliveryOccupant> occupants)
    {
        var shapes = localShapes.Select(box => new Aabb(box.Position + area.Origin + offset, box.Size)).ToArray();
        if (area.FloorClearance.HasArea() && !shapes.All(shape => WithinClearance(area, shape)))
            return false;

        var lowest = DeliveryOccupants.ItemBottom(localShapes, 0f) + offset.Y;
        var highest = localBounds.End.Y + offset.Y;
        foreach (var occupant in occupants)
        {
            var eps = DeliveryTuning.OverlapEpsilon;
            var heightsOverlap = lowest < occupant.Top - eps && occupant.Bottom < highest - eps;
            if (heightsOverlap && shapes.Any(shape => occupant.Shapes.Any(other => ShapesOverlap(shape, other))))
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Whether an item stacked at <paramref name="offset" /> would rest on something under all of it: seen from
    ///     above, each of its shapes lies inside a shape whose top is the stack top it rests on, give or take
    ///     <see cref="DeliveryTuning.SupportTolerance" />. So a shelf box is never stacked on a booster, and nothing
    ///     hangs in the air.
    /// </summary>
    public static bool Supported(
        DeliveryArea area, IReadOnlyList<Aabb> localShapes, Vector3 offset, float stackTop,
        IReadOnlyList<DeliveryOccupant> occupants)
    {
        var supports = occupants
            .SelectMany(occupant => occupant.Shapes)
            .Where(shape => CoreMath.Abs(
                                CoreMath.Max(shape.End.Y - area.Origin.Y, DeliveryTuning.MinItemHeight) - stackTop)
                            <= DeliveryTuning.SupportTolerance)
            .ToArray();
        return localShapes
            .Select(box => new Aabb(box.Position + area.Origin + offset, box.Size))
            .All(shape => supports.Any(support => Holds(support, shape)));
    }

    /// <summary>Whether a world-space box stays inside the area's floor clearance, to within the epsilon.</summary>
    public static bool WithinClearance(DeliveryArea area, Aabb shape)
    {
        var clearance = area.FloorClearance;
        var floor = new Rect2(
            area.Origin.X + clearance.Position.X,
            area.Origin.Z + clearance.Position.Y,
            clearance.Size.X,
            clearance.Size.Y);
        var eps = DeliveryTuning.OverlapEpsilon;
        return shape.Position.X >= floor.Position.X - eps && shape.End.X <= floor.End.X + eps
               && shape.Position.Z >= floor.Position.Y - eps && shape.End.Z <= floor.End.Y + eps;
    }

    /// <summary>Whether two boxes overlap seen from above, by more than the epsilon on both X and Z.</summary>
    public static bool ShapesOverlap(Aabb a, Aabb b) =>
        Overlap1D(a.Position.X, a.End.X, b.Position.X, b.End.X)
        && Overlap1D(a.Position.Z, a.End.Z, b.Position.Z, b.End.Z);

    // Seen from above, the support's top covers the shape, letting the shape overhang by the tolerance on each side.
    private static bool Holds(Aabb support, Aabb shape)
    {
        var tolerance = DeliveryTuning.SupportTolerance;
        return shape.Position.X >= support.Position.X - tolerance && shape.End.X <= support.End.X + tolerance
               && shape.Position.Z >= support.Position.Z - tolerance && shape.End.Z <= support.End.Z + tolerance;
    }

    // ASSUMPTION: "overlap" means the shared span is longer than the epsilon. Measuring the spans shrunk by the epsilon
    // would count a point inside a box as overlapping it, and the zero-size boxes of a shapeless item must never do so.
    private static bool Overlap1D(float aMin, float aMax, float bMin, float bMax) =>
        CoreMath.Min(aMax, bMax) - CoreMath.Max(aMin, bMin) > DeliveryTuning.OverlapEpsilon;
}
