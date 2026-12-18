using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// TerrainMeshPlan: each quad with a tile joins the mesh, the others are counted as skipped, and the counts and the
/// terrain variety read back as the log text.
/// </summary>
[TestSuite]
public class TerrainMeshPlanTest
{
    private const string Grass = "grass";

    private static ITransitionResolver ResolverWithASolidTile(Vector2I? tile)
    {
        var resolver = Substitute.For<ITransitionResolver>();
        resolver.ResolveSolidFill(Arg.Any<string>()).Returns(tile);
        return resolver;
    }

    [TestCase]
    public void QuadsWithABackgroundAndATileAreRenderedAsSixVerticesEach()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        foreach (var quad in mesh.Quads)
            quad.BackgroundTileId = Grass;

        var data = TerrainMeshPlan.Build(mesh, ResolverWithASolidTile(new Vector2I(2, 3)), new Vector2(64, 64));

        AssertThat(data.QuadsRendered).IsEqual(4);
        AssertThat(data.QuadsSkipped).IsEqual(0);
        AssertThat(data.Vertices.Count).IsEqual(24);
        AssertThat(data.VarietyText).IsEqual("Terrain variety: grass=4");
        AssertThat(data.SummaryText).IsEqual("Built mesh: 4 quads rendered, 0 skipped");
    }

    [TestCase]
    public void QuadsWithNoBackgroundAreSkipped()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        mesh.Quads[0].BackgroundTileId = Grass;

        var data = TerrainMeshPlan.Build(mesh, ResolverWithASolidTile(new Vector2I(0, 0)), new Vector2(64, 64));

        AssertThat(data.QuadsRendered).IsEqual(1);
        AssertThat(data.QuadsSkipped).IsEqual(3);
        AssertThat(data.Vertices.Count).IsEqual(6);
    }

    [TestCase]
    public void QuadsTheResolverGivesNoTileAreSkippedAndTheMeshHasNoVariety()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        foreach (var quad in mesh.Quads)
            quad.BackgroundTileId = Grass;

        var data = TerrainMeshPlan.Build(mesh, ResolverWithASolidTile(null), new Vector2(64, 64));

        AssertThat(data.QuadsRendered).IsEqual(0);
        AssertThat(data.QuadsSkipped).IsEqual(4);
        AssertThat(data.Vertices.Count).IsEqual(0);
        AssertThat(data.VarietyText).IsNull();
    }

    [TestCase]
    public void TheUvsReadTheTileOverTheAtlasSize()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        mesh.Quads[0].BackgroundTileId = Grass;

        var data = TerrainMeshPlan.Build(mesh, ResolverWithASolidTile(new Vector2I(1, 0)), new Vector2(64, 16));

        // Tile (1, 0) of a 64x16 atlas spans u 0.25 to 0.5 and the whole height
        AssertThat(data.Vertices[0].Uv).IsEqual(new Vector2(0.25f, 1f));
        AssertThat(data.Vertices[2].Uv).IsEqual(new Vector2(0.5f, 0f));
    }
}
