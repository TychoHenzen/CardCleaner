using CardCleaner.Scripts.Core.Utilities;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     The physics queries behind a placement session: whether a pose is blocked by a solid body, and which placed
///     piece the camera is looking at.
/// </summary>
internal static class FurnitureProbe
{
    /// <summary>The collision layer that placed furniture and the shop walls sit on.</summary>
    private const uint FurnitureLayerMask = 1;

    public static bool IsBlocked(World3D world, FurnitureItem item, FurniturePose pose)
    {
        var volume = FurnitureVolume.Probe(item.Footprint, item.Height, pose);
        var shape = new BoxShape3D { Size = new Vector3(volume.Width, volume.Height, volume.Depth) };
        var centre = new Vector3(volume.CentreX, volume.CentreY, volume.CentreZ);
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, centre),
            CollisionMask = FurnitureLayerMask
        };
        // The space has no state before its first physics frame, so nothing can be blocking yet.
        return world.DirectSpaceState?.IntersectShape(query, 1).Count > 0;
    }

    public static PlacedFurniture? Aimed(World3D world, Camera3D camera)
    {
        var from = camera.GlobalPosition;
        var to = from - camera.GlobalBasis.Z * FurnitureVolume.PickUpReach;
        var query = PhysicsRayQueryParameters3D.Create(from, to, FurnitureLayerMask);
        // The player's capsule is on the furniture layer too and the camera sits on its top.
        query.Exclude = CameraRay.OwnBodies(camera);
        var result = world.DirectSpaceState.IntersectRay(query);
        if (result.Count == 0 || result["collider"].Obj is not Node3D hit)
            return null;

        Node? node = hit;
        while (node != null && node is not PlacedFurniture)
            node = node.GetParent();
        return node as PlacedFurniture;
    }
}
