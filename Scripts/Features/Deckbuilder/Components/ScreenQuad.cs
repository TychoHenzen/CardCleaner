using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// The corners of the quad that shows a viewport on the world map screen, with the UV coordinates that map the
/// texture onto it. The quad is centred on the origin and faces the camera.
/// </summary>
internal static class ScreenQuad
{
    /// <summary>The corners, bottom-left, bottom-right, top-right and top-left, for a quad of this half size.</summary>
    internal static Vector3[] Vertices(float halfWidth, float halfHeight) =>
    [
        new(-halfWidth, -halfHeight, 0),
        new(halfWidth, -halfHeight, 0),
        new(halfWidth, halfHeight, 0),
        new(-halfWidth, halfHeight, 0)
    ];

    /// <summary>The texture coordinate of each corner: the texture's bottom edge at the quad's bottom edge.</summary>
    internal static Vector2[] Uvs() => [new(0, 1), new(1, 1), new(1, 0), new(0, 0)];

    /// <summary>Two triangles that make the quad.</summary>
    internal static int[] Indices() => [0, 1, 2, 0, 2, 3];

    /// <summary>Every corner's normal points toward the camera.</summary>
    internal static Vector3[] Normals() => [Vector3.Forward, Vector3.Forward, Vector3.Forward, Vector3.Forward];
}
