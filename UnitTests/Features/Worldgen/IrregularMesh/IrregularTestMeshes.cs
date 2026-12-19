using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// The small irregular meshes the plain unit suites of the map share.
/// </summary>
internal static class IrregularTestMeshes
{
    /// <summary>
    /// A 2x2 grid of 16-unit quads over 9 vertices, every vertex of terrain type <paramref name="terrainType"/>:
    /// quad 0 bottom-left, 1 bottom-right, 2 top-left, 3 top-right. Quads 0 and 3 touch only at a corner.
    /// </summary>
    internal static IrregularMeshNs.IrregularMesh TwoByTwo(int terrainType = 1)
    {
        var mesh = new IrregularMeshNs.IrregularMesh();
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                var id = mesh.AddVertex(new Vector2(x * 16, y * 16));
                mesh.Vertices[id].TerrainType = terrainType;
            }
        }

        mesh.AddQuad(new[] { 0, 1, 4, 3 });
        mesh.AddQuad(new[] { 1, 2, 5, 4 });
        mesh.AddQuad(new[] { 3, 4, 7, 6 });
        mesh.AddQuad(new[] { 4, 5, 8, 7 });
        mesh.UpdateAllCachedProperties();
        mesh.BuildAdjacency();
        return mesh;
    }
}
