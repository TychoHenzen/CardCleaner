using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Building;

/// <summary>The bake settings of the shop's navigation mesh, and when a path counts as reaching its target.</summary>
public static class NavigationBake
{
    /// <summary>The agent radius the mesh is baked for.</summary>
    public const float AgentRadiusMeters = 0.25f;

    /// <summary>
    ///     Customers and the restocker are a 1.7 m capsule raised 0.95 m (Customer.tscn, Restocker.tscn), so their top
    ///     is at 1.8 m. Godot rounds the agent height up to whole cells of <see cref="BakeCellHeight" /> and warns on
    ///     every bake when it has to, so the height is 2.0 m: 8 cells, the lowest whole number of cells above that top.
    /// </summary>
    public const float AgentHeightMeters = 2.0f;

    /// <summary>
    ///     Equal to the default navigation map cell size (navigation/3d/default_cell_size and default_cell_height),
    ///     so the baked edges merge with the map without changing any project or map setting.
    /// </summary>
    public const float BakeCellSize = 0.25f;

    /// <summary>The cell height, equal to the default of the navigation map.</summary>
    public const float BakeCellHeight = 0.25f;

    /// <summary>
    ///     A path to a target that cannot be reached ends at the closest reachable point; that point is farther than
    ///     this on the XZ plane. Height is ignored: the baked surface is above the markers' y.
    /// </summary>
    public const float ReachTolerance = 0.5f;

    /// <summary>The error for a region with no NavigationMesh to take its bake settings from.</summary>
    public const string MissingSettingsMessage =
        "ShopNavigationRegion needs a NavigationMesh in the scene to take its bake settings from.";

    /// <summary>
    ///     True when the first bake has to wait for its scene to be ready: the nodes after the region build their
    /// colliders in
    ///     their own _Ready, so baking before they are ready would leave the starting furniture out of the mesh.
    /// </summary>
    public static bool WaitsForScene(bool sceneReady) => !sceneReady;

    /// <summary>True when the path ends within the tolerance of the target on the XZ plane.</summary>
    public static bool Reaches(IReadOnlyList<Vector3> path, Vector3 to)
    {
        if (path.Count == 0)
            return false;

        var end = path[^1];
        return new Vector2(end.X, end.Z).DistanceTo(new Vector2(to.X, to.Z)) <= ReachTolerance;
    }
}
