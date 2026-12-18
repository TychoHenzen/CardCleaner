using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Positions and zooms the 2D camera inside the world map viewport, for the biome preview and for a rendered map.
/// What the camera does comes from <see cref="WorldMapCameraMath"/>.
/// </summary>
internal sealed class WorldMapCameraRig
{
    private readonly SubViewport? _viewport;
    private Camera2D? _camera2D;

    internal WorldMapCameraRig(SubViewport? viewport)
    {
        _viewport = viewport;
    }

    internal void ConfigureForPreview()
    {
        if (_viewport == null) return;

        _camera2D ??= _viewport.GetNodeOrNull<Camera2D>("Camera2D");
        if (_camera2D == null) return;

        _camera2D.GlobalPosition = WorldMapCameraMath.PreviewCenter(_viewport.Size);
        _camera2D.Zoom = Vector2.One;
        _camera2D.Enabled = true;
    }

    internal void ResizeViewport(Vector2I mapSize, int tileSize)
    {
        if (_viewport == null) return;

        _viewport.Size = WorldMapCameraMath.ViewportSizeFor(mapSize, tileSize);
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.WhenParentVisible;

        _camera2D = _viewport.GetNodeOrNull<Camera2D>("Camera2D");
        if (_camera2D != null) _camera2D.Enabled = true;
    }

    internal void FitToMap(TileMapLayer? terrainLayer, int tileSize)
    {
        if (_camera2D == null || terrainLayer == null || _viewport == null) return;

        var fit = WorldMapCameraMath.Fit(terrainLayer.Position, terrainLayer.GetUsedRect(), tileSize, _viewport.Size);
        if (fit is not { } view) return;

        _camera2D.GlobalPosition = view.Center;
        _camera2D.Zoom = view.Zoom;
    }
}
