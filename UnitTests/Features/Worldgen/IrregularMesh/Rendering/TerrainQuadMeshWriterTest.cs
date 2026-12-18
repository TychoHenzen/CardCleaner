using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// TerrainQuadMeshWriter: a quad becomes two triangles that sample its atlas tile.
/// </summary>
[TestSuite]
public class TerrainQuadMeshWriterTest
{
    private static readonly Vector2[] Corners = [new(0, 0), new(16, 0), new(16, 16), new(0, 16)];

    [TestCase]
    public void AQuadAddsTwoTrianglesInTheOrderSwSeNeAndSwNeNw()
    {
        var vertices = new List<MeshVertex2D>();

        new TerrainQuadMeshWriter(new Vector2(64, 32), 16).AddQuad(vertices, Corners, new Vector2I(1, 0));

        AssertThat(vertices.Count).IsEqual(6);
        AssertThat(vertices[0].Position).IsEqual(Corners[0]);
        AssertThat(vertices[1].Position).IsEqual(Corners[1]);
        AssertThat(vertices[2].Position).IsEqual(Corners[2]);
        AssertThat(vertices[3].Position).IsEqual(Corners[0]);
        AssertThat(vertices[4].Position).IsEqual(Corners[2]);
        AssertThat(vertices[5].Position).IsEqual(Corners[3]);
    }

    [TestCase]
    public void TheUvsFrameTheTileOfTheAtlasWithItsSouthWestCornerAtTheBottom()
    {
        var vertices = new List<MeshVertex2D>();

        new TerrainQuadMeshWriter(new Vector2(64, 32), 16).AddQuad(vertices, Corners, new Vector2I(1, 1));

        // Tile (1, 1) of a 64x32 atlas of 16-pixel tiles spans u 0.25 to 0.5 and v 0.5 to 1
        AssertThat(vertices[0].Uv).IsEqual(new Vector2(0.25f, 1f));
        AssertThat(vertices[1].Uv).IsEqual(new Vector2(0.5f, 1f));
        AssertThat(vertices[2].Uv).IsEqual(new Vector2(0.5f, 0.5f));
        AssertThat(vertices[5].Uv).IsEqual(new Vector2(0.25f, 0.5f));
    }
}
