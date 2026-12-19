using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// How the map's viewport and camera frame a mesh: the viewport size and the camera position that centre it.
/// </summary>
internal readonly record struct ViewportFraming(Vector2I Size, Vector2 CameraCenter)
{
    /// <summary>
    /// Frames the mesh bounds at the world scale with a padding of two scale units on every side.
    /// </summary>
    internal static ViewportFraming For((Vector2 Min, Vector2 Max) bounds, float scale)
    {
        var meshWidth = (bounds.Max.X - bounds.Min.X) * scale;
        var meshHeight = (bounds.Max.Y - bounds.Min.Y) * scale;
        var padding = scale * 2;

        return new ViewportFraming(
            new Vector2I((int)(meshWidth + padding * 2), (int)(meshHeight + padding * 2)),
            new Vector2((bounds.Min.X + bounds.Max.X) / 2 * scale, (bounds.Min.Y + bounds.Max.Y) / 2 * scale));
    }
}
