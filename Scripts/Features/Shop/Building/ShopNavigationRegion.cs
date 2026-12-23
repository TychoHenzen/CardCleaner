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
    private NavigationMesh? _settings;

    public int RebakeCount { get; private set; }

    public override void _Ready()
    {
        _settings = NavigationMesh;

        // Nodes build colliders in their own _Ready (a placed piece of furniture its footprint box), and the ones
        // after this region in the tree are not ready yet, so the first bake waits for the whole scene. Baking here
        // left the starting furniture out of the mesh, and paths ran through it until something rebaked.
        if (Owner is { } scene && NavigationBake.WaitsForScene(scene.IsNodeReady()))
        {
            scene.Connect(Node.SignalName.Ready, Callable.From(Rebake), (uint)ConnectFlags.OneShot);
            return;
        }

        Rebake();
    }

    public void Rebake()
    {
        var settings = _settings ?? throw new InvalidOperationException(NavigationBake.MissingSettingsMessage);

        var mesh = (NavigationMesh)settings.Duplicate();
        mesh.AgentRadius = NavigationBake.AgentRadiusMeters;
        mesh.AgentHeight = NavigationBake.AgentHeightMeters;
        mesh.CellSize = NavigationBake.BakeCellSize;
        mesh.CellHeight = NavigationBake.BakeCellHeight;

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
        return NavigationBake.Reaches(NavigationServer3D.MapGetPath(GetNavigationMap(), from, to, true), to);
    }
}
