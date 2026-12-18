using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// The plain parts of the editor preview: its revert defaults, the mesh it generates and the overlay it draws.
/// </summary>
[TestSuite]
public class IrregularMeshPreviewPlanTest
{
    [TestCase]
    public void WholeAndDecimalPropertiesHaveTheirDefaultsAndOthersHaveNone()
    {
        AssertThat(IrregularMeshPreviewDefaults.IntFor("Rings")).IsEqual(6);
        AssertThat(IrregularMeshPreviewDefaults.IntFor("Seed")).IsEqual(12345);
        AssertThat(IrregularMeshPreviewDefaults.FloatFor("VisualScale")).IsEqual(50f);
        AssertThat(IrregularMeshPreviewDefaults.FloatFor("MergeProbability")).IsEqual(0.7f);
        AssertThat(IrregularMeshPreviewDefaults.IntFor("ShowVertices")).IsNull();
        AssertThat(IrregularMeshPreviewDefaults.FloatFor("Rings")).IsNull();
    }

    [TestCase]
    public void TheSameSettingsGenerateTheSameMeshAndReportWhatTheyDid()
    {
        var first = IrregularMeshPreviewGeneration.Generate(2, 1f, 0.7f, 2, 7, 2);
        var second = IrregularMeshPreviewGeneration.Generate(2, 1f, 0.7f, 2, 7, 2);

        AssertThat(first.Mesh.Quads.Count).IsGreater(0);
        AssertThat(second.Mesh.Quads.Count).IsEqual(first.Mesh.Quads.Count);
        AssertThat(first.GenerationText).StartsWith("Generating mesh: rings=2, hexRadius=1, merge=0");
        AssertThat(first.GenerationText).EndsWith("relax=2, seed=7");
        AssertThat(first.TerrainText).StartsWith("Terrain assigned: ");
        AssertThat(first.TerrainText).EndsWith($"/{first.Mesh.Vertices.Count} vertices filled");
        AssertThat(second.TerrainText).IsEqual(first.TerrainText);
    }

    [TestCase]
    public void TheScreenScaleFlipsY()
    {
        AssertThat(PreviewOverlay.ScreenScale(50f)).IsEqual(new Vector2(50f, -50f));
    }

    [TestCase]
    public void TheOverlayDrawsOnlyTheLayersSwitchedOn()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var none = PreviewOverlay.Build(mesh, 10f, false, false);
        var wire = PreviewOverlay.Build(mesh, 10f, true, false);
        var vertices = PreviewOverlay.Build(mesh, 10f, false, true);

        AssertThat(none.Count).IsEqual(0);
        AssertThat(wire.Count).IsEqual(16);
        AssertThat(vertices.Count).IsGreater(8);
    }

    [TestCase]
    public void TheWireframeIsTransformedAndYIsFlipped()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var corners = mesh.Quads[0].GetCornerPositions();

        var line = (LineCommand)PreviewOverlay.Build(mesh, 10f, true, false)[0];

        AssertThat(line.From).IsEqual(new Vector2(corners[0].X * 10f, -corners[0].Y * 10f));
        AssertThat(line.Color).IsEqual(new Color(0.2f, 0.2f, 0.2f, 0.5f));
    }

    [TestCase]
    public void GrassVerticesAreGreenAndBoundaryVerticesGetALargerRing()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        mesh.Vertices[0].TerrainType = 0;

        var commands = PreviewOverlay.Build(mesh, 1f, false, true);

        var corner = (CircleCommand)commands[0];
        AssertThat(corner.Color).IsEqual(new Color(0.6f, 0.5f, 0.4f));
        AssertThat(commands.OfType<CircleCommand>().Any(c => c.Color == new Color(0.0f, 0.5f, 0.0f))).IsTrue();
        AssertThat(commands.OfType<CircleCommand>().Any(c => c.Radius == 5f && c.Color.A == 0.5f)).IsTrue();
    }
}
