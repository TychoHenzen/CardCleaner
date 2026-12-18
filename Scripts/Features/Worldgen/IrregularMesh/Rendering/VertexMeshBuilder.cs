using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// Writes the vertices a planner computed into an engine mesh, the one place the terrain, solid and fog meshes touch
/// <see cref="SurfaceTool"/>.
/// </summary>
internal static class VertexMeshBuilder
{
    /// <summary>
    /// Builds the triangle mesh, in the order of the vertices. <paramref name="withUv"/> and
    /// <paramref name="withColor"/> choose which attributes each vertex carries.
    /// </summary>
    internal static ArrayMesh Build(IReadOnlyList<MeshVertex2D> vertices, bool withUv, bool withColor, bool normals)
    {
        var surfaceTool = new SurfaceTool();
        surfaceTool.Begin(Mesh.PrimitiveType.Triangles);

        foreach (var vertex in vertices)
        {
            if (withColor)
                surfaceTool.SetColor(vertex.Color);
            if (withUv)
                surfaceTool.SetUV(vertex.Uv);
            surfaceTool.AddVertex(new Vector3(vertex.Position.X, vertex.Position.Y, 0));
        }

        if (normals)
            surfaceTool.GenerateNormals();
        return surfaceTool.Commit();
    }
}
