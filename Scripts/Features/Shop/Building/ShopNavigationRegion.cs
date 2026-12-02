using System;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Building;

/// <summary>
///     Bakes the shop's navigation mesh from the static colliders of the
///     "shop_navigation" group once the scene is ready, and again on
///     <see cref="Rebake" /> (for example after a wall, door or furniture
///     changes). The scene's own NavigationMesh holds the bake settings only;
///     the baked mesh is a copy, so no polygons are ever stored in the scene
///     file. <see cref="RebakeCount" /> counts every bake, the first one
///     included.
/// </summary>
public partial class ShopNavigationRegion : NavigationRegion3D
{
    private const float AgentRadiusMeters = 0.25f;

    // Customers and the restocker are a 1.7 m capsule raised 0.95 m (Customer.tscn, Restocker.tscn), so their top
    // is at 1.8 m. Godot rounds the agent height up to whole cells of BakeCellHeight and warns on every bake when
    // it has to, so the height is 2.0 m: 8 cells, the lowest whole number of cells above that top.
    private const float AgentHeightMeters = 2.0f;

    // Equal to the default navigation map cell size (navigation/3d/default_cell_size and default_cell_height), so
    // the baked edges merge with the map without changing any project or map setting.
    private const float BakeCellSize = 0.25f;
    private const float BakeCellHeight = 0.25f;

    // A path to a target that cannot be reached ends at the closest reachable point; that point is farther than this
    // on the XZ plane. Height is ignored: the baked surface is above the markers' y.
    private const float ReachTolerance = 0.5f;

    private NavigationMesh? _settings;

    public int RebakeCount { get; private set; }

    public override void _Ready()
    {
        _settings = NavigationMesh;

        // Nodes build colliders in their own _Ready (a placed piece of furniture its footprint box), and the ones
        // after this region in the tree are not ready yet, so the first bake waits for the whole scene. Baking here
        // left the starting furniture out of the mesh, and paths ran through it until something rebaked.
        if (Owner is { } scene && !scene.IsNodeReady())
        {
            scene.Connect(Node.SignalName.Ready, Callable.From(Rebake), (uint)ConnectFlags.OneShot);
            return;
        }

        Rebake();
    }

    public void Rebake()
    {
        var settings = _settings ?? throw new InvalidOperationException(
            "ShopNavigationRegion needs a NavigationMesh in the scene to take its bake settings from.");

        var mesh = (NavigationMesh)settings.Duplicate();
        mesh.AgentRadius = AgentRadiusMeters;
        mesh.AgentHeight = AgentHeightMeters;
        mesh.CellSize = BakeCellSize;
        mesh.CellHeight = BakeCellHeight;

        var source = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(mesh, source, this);
        NavigationServer3D.BakeFromSourceGeometryData(mesh, source);

        NavigationMesh = mesh;
        // MapForceUpdate is obsolete because it does not fit asynchronous map updates. The project builds
        // navigation maps synchronously (navigation/world/map_use_async_iterations=false, pinned by
        // NavigationMapSyncSettingTest), the one mode in which a forced update is supported, so the call stays.
#pragma warning disable CS0618
        NavigationServer3D.MapForceUpdate(GetNavigationMap());
#pragma warning restore CS0618
        RebakeCount++;
    }

    public bool Reaches(Vector3 from, Vector3 to)
    {
        var path = NavigationServer3D.MapGetPath(GetNavigationMap(), from, to, true);
        if (path.Length == 0)
        {
            return false;
        }

        var end = path[^1];
        return new Vector2(end.X, end.Z).DistanceTo(new Vector2(to.X, to.Z)) <= ReachTolerance;
    }
}
