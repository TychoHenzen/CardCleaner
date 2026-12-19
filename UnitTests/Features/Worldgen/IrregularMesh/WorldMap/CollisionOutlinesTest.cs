using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// CollisionOutlines: one polygon per opaque quad, with the quad's corners in world space.
/// </summary>
[TestSuite]
public class CollisionOutlinesTest
{
    private static readonly Vector2 WorldOffset = new(10f, 20f);

    [TestCase]
    public void NoOutlinesWhenNoQuadIsOpaque()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var mapData = new IrregularMeshNs.IrregularMeshMapData(mesh);

        AssertThat(CollisionOutlines.OpaquePolygons(mesh, mapData, 1f, Vector2.Zero).Count).IsEqual(0);
    }

    [TestCase]
    public void OneOutlinePerOpaqueQuad()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var mapData = new IrregularMeshNs.IrregularMeshMapData(mesh);
        mapData.PlaceStructure(0);
        mapData.PlaceStructure(3);

        AssertThat(CollisionOutlines.OpaquePolygons(mesh, mapData, 1f, Vector2.Zero).Count).IsEqual(2);
    }

    [TestCase]
    public void TheOutlineIsTheQuadCornersInWorldSpace()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var mapData = new IrregularMeshNs.IrregularMeshMapData(mesh);
        mapData.PlaceStructure(0);

        var polygon = CollisionOutlines.OpaquePolygons(mesh, mapData, 2f, WorldOffset).Single();

        // Quad 0 spans (0,0)-(16,16) in mesh space. Scaled by 2 and offset by (10,20) it spans (10,20)-(42,52).
        var corners = polygon.OrderBy(p => p.X).ThenBy(p => p.Y).ToArray();
        AssertThat(corners).IsEqual(new[]
        {
            new Vector2(10f, 20f), new Vector2(10f, 52f), new Vector2(42f, 20f), new Vector2(42f, 52f)
        });
    }
}
