using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     How a captured stock item lies on the counter: the thinnest side up when the item is flat, its middle on the
///     origin and its underside on the counter. Pure maths on value types, so a plain test reaches it.
/// </summary>
public static class StockLayout
{
    // An item whose thinnest side is under this share of its middle side counts as flat and is laid down.
    private const float FlatRatio = 0.34f;

    /// <summary>Where a captured item sits: the transform that lays it, and its size once laid.</summary>
    public readonly record struct Laid(Transform3D Placed, Vector3 Size);

    /// <summary>Plans the pose of an item whose parts fill <paramref name="bounds" />.</summary>
    public static Laid Plan(Aabb bounds)
    {
        var lay = new Transform3D(LayFlat(bounds.Size), Vector3.Zero);
        var laid = lay * bounds;
        var centre = laid.GetCenter();
        var placed = new Transform3D(Basis.Identity, new Vector3(-centre.X, -laid.Position.Y, -centre.Z)) * lay;
        return new Laid(placed, laid.Size);
    }

    /// <summary>The box that holds every given box.</summary>
    public static Aabb Merge(IReadOnlyList<Aabb> boxes) =>
        boxes.Skip(1).Aggregate(boxes[0], (merged, box) => merged.Merge(box));

    // The rotation that turns the thinnest side up when the item is flat, else none.
    private static Basis LayFlat(Vector3 size)
    {
        var sides = new[] { size.X, size.Y, size.Z };
        var thinnest = 0;
        for (var axis = 1; axis < sides.Length; axis++)
        {
            if (sides[axis] < sides[thinnest])
                thinnest = axis;
        }

        Array.Sort(sides);
        if (thinnest == 1 || sides[0] >= sides[1] * FlatRatio)
            return Basis.Identity;

        return thinnest == 0
            ? new Basis(Vector3.Back, MathF.PI / 2f)
            : new Basis(Vector3.Right, -MathF.PI / 2f);
    }
}
