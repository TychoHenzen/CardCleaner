using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     Reads the footprint of an item's collision shapes off its nodes, as boxes the placement rules can use.
/// </summary>
internal static class DeliveryFootprints
{
    /// <summary>
    ///     World bounds of each footprint shape under the item, one box per shape. An item without any shape counts as
    ///     a single point at its origin.
    /// </summary>
    public static Aabb[] WorldShapeBounds(Node3D item)
    {
        var boxes = FootprintShapes(item)
            .Select(collider => collider.GlobalTransform * ShapeBounds(collider.Shape))
            .ToArray();
        if (boxes.Length == 0)
            return [new Aabb(item.GlobalPosition, Vector3.Zero)];
        return boxes;
    }

    /// <summary>
    ///     Bounds of each footprint shape in the item's own space, usable before it enters the tree. An item without
    ///     any shape has none.
    /// </summary>
    public static Aabb[] LocalShapeBounds(Node3D item) =>
        FootprintShapes(item)
            .Select(collider => ToItem(collider, item) * ShapeBounds(collider.Shape))
            .ToArray();

    // The transform from a collider's space to the item's, through every node in between.
    private static Transform3D ToItem(Node3D collider, Node3D item)
    {
        var toItem = Transform3D.Identity;
        for (Node? step = collider; step is Node3D spatial && spatial != item; step = step.GetParent())
            toItem = spatial.Transform * toItem;
        return toItem;
    }

    // Every enabled shape except an Area3D's, which takes up no space, and except any shape under a node in
    // NoFootprintGroup. A trigger under a node in FootprintGroup counts after all (a holder the player must see as
    // belonging to this item, such as an arcade cabinet's).
    private static IEnumerable<CollisionShape3D> FootprintShapes(Node3D item) =>
        item.FindChildren("*", nameof(CollisionShape3D), true, false)
            .OfType<CollisionShape3D>()
            .Where(collider => collider is { Disabled: false, Shape: not null }
                               && !IsUnder(collider, item, DeliveryTuning.NoFootprintGroup)
                               && (collider.GetParent() is not Area3D
                                   || IsUnder(collider, item, DeliveryTuning.FootprintGroup)));

    /// <summary>
    ///     Whether a node between <paramref name="collider" /> and <paramref name="item" /> is in
    ///     <paramref name="group" />. The collider's own body counts; the item root does not.
    /// </summary>
    private static bool IsUnder(Node collider, Node item, string group)
    {
        for (var step = collider.GetParent(); step != null && step != item; step = step.GetParent())
        {
            if (step.IsInGroup(group))
                return true;
        }

        return false;
    }

    private static Aabb ShapeBounds(Shape3D shape) =>
        shape is BoxShape3D box
            ? new Aabb(-box.Size / 2f, box.Size)
            : shape.GetDebugMesh().GetAabb();
}
