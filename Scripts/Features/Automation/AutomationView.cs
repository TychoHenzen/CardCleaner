using System.Linq;
using CardCleaner.Scripts.Core.Utilities;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Finds the player, the camera and the named nodes of the running tree for the commands.</summary>
public static class AutomationView
{
    public static Node3D? FindPlayer(SceneTree tree) =>
        tree.GetNodesInGroup(ViewMath.PlayerGroup).OfType<Node3D>().FirstOrDefault(n => n.IsInsideTree());

    public static Vector3 Forward(Camera3D camera) => -camera.GlobalBasis.Z;

    /// <summary>What the current 3D camera sees, or null when there is none.</summary>
    public static ViewReading? Reading(SceneTree tree)
    {
        if (tree.Root.GetCamera3D() is not { } camera)
            return null;
        ViewHit? hit = null;
        if (LookHit(camera) is { } ray)
            hit = new ViewHit(VariantJson.ToJson(ray["collider"]), ray["position"].AsVector3());
        return new ViewReading(camera.GlobalPosition, Forward(camera), hit);
    }

    /// <summary>The node at a path, see <see cref="NodeResolution.Resolve{T}" />, or null.</summary>
    public static Node? ResolveNode(SceneTree tree, string path) =>
        NodeResolution.Resolve(path, p => tree.Root.GetNodeOrNull(p), tree.CurrentScene,
            (scene, p) => scene.GetNodeOrNull(p), (scene, p) => scene.FindChild(p, true, false));

    // The first physics body on the camera's centre ray, as the raw IntersectRay dictionary.
    private static Godot.Collections.Dictionary? LookHit(Camera3D camera)
    {
        var from = camera.GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from + Forward(camera) * ViewMath.LookRayMeters);
        query.CollideWithAreas = true;
        query.Exclude = CameraRay.OwnBodies(camera);
        var hit = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 ? null : hit;
    }
}
