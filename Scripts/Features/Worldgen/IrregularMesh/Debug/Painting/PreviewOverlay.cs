using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// Plans the editor preview overlays (wireframe and vertex markers) with the mesh-to-screen transform of the preview.
/// </summary>
internal static class PreviewOverlay
{
    private static readonly Color WireColor = new(0.2f, 0.2f, 0.2f, 0.5f);
    private static readonly Color GrassVertex = new(0.0f, 0.5f, 0.0f);
    private static readonly Color OtherVertex = new(0.6f, 0.5f, 0.4f);

    /// <summary>Pixels per world unit, with Y flipped for screen coordinates.</summary>
    internal static Vector2 ScreenScale(float visualScale) => new(visualScale, -visualScale);

    internal static List<DrawCommand> Build(IIrregularMesh mesh, float visualScale, bool wireframe, bool vertices)
    {
        var transform = Transform2D.Identity.Scaled(ScreenScale(visualScale));
        var commands = new List<DrawCommand>();

        if (wireframe)
            AddWireframe(commands, mesh, transform);
        if (vertices)
            AddVertices(commands, mesh, transform);
        return commands;
    }

    private static void AddWireframe(List<DrawCommand> commands, IIrregularMesh mesh, Transform2D transform)
    {
        foreach (var quad in mesh.Quads)
        {
            var corners = quad.GetCornerPositions();
            if (corners.Length != 4) continue;

            for (var i = 0; i < 4; i++)
                commands.Add(new LineCommand(transform * corners[i], transform * corners[(i + 1) % 4], WireColor, 1f));
        }
    }

    private static void AddVertices(List<DrawCommand> commands, IIrregularMesh mesh, Transform2D transform)
    {
        foreach (var vertex in mesh.Vertices)
        {
            var pos = transform * vertex.Position;
            var color = vertex.TerrainType == 1 ? GrassVertex : OtherVertex;
            var size = vertex.IsBoundary ? 4f : 3f;
            commands.Add(new CircleCommand(pos, size, color));

            if (vertex.IsBoundary)
                commands.Add(new CircleCommand(pos, size + 1, Colors.White with { A = 0.5f }));
        }
    }
}
