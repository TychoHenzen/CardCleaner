using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Data;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// What is solid inside the neighbourhood's boundary, for the suites that check the boundary and the jumps against it:
/// the world box of every static shape the player can walk up to, and how high a jump lifts the player's feet.
/// </summary>
public static class NeighbourhoodSolids
{
    /// <summary>
    /// Every static shape the player can reach, with its world box: the shop, the street and the buildings, but not
    /// the boundary's own walls, the ground slab, or the arcade, which lies underground.
    /// </summary>
    public static List<(CollisionShape3D Shape, Aabb Box)> SolidsInside(Node shop) =>
        SceneNodes.Descendants(shop)
            .OfType<CollisionShape3D>()
            .Where(shape => shape is { Shape: not null, Disabled: false } && shape.GetParent() is StaticBody3D)
            .Where(shape => !IsPartOf(shape, "Boundary") && !IsPartOf(shape, "GroundBody"))
            .Where(shape => !IsPartOf(shape, "Workshop"))
            .Select(shape => (shape, BoxOf(shape)))
            .ToList();

    /// <summary>The height of the highest solid thing inside the boundary: the highest place to stand.</summary>
    public static float HighestTop(Node shop) => SolidsInside(shop).Max(solid => solid.Box.End.Y);

    /// <summary>How high a jump lifts the player's feet: v squared over twice the gravity.</summary>
    public static float JumpApex(Node shop)
    {
        var jump = shop.GetNode<GameSettings>("Services/GameSettings").JumpVelocity;
        var gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();
        return jump * jump / (2f * gravity);
    }

    public static Aabb BoxOf(CollisionShape3D shape)
    {
        var local = shape.Shape switch
        {
            BoxShape3D box => new Aabb(-box.Size / 2f, box.Size),
            ConvexPolygonShape3D convex => Bounds(convex.Points),
            var other => other.GetDebugMesh().GetAabb(),
        };
        return shape.GlobalTransform * local;
    }

    private static bool IsPartOf(Node node, string ancestor) =>
        node.GetPath().ToString().Contains($"/{ancestor}/");

    private static Aabb Bounds(Vector3[] points) =>
        points.Skip(1).Aggregate(new Aabb(points[0], Vector3.Zero), (box, point) => box.Expand(point));
}
