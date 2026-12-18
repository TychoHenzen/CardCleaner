using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// MeshDebugOverlay: which commands the debug overlay draws for each option, in the order it draws them.
/// </summary>
[TestSuite]
public class MeshDebugOverlayTest
{
    private static readonly DebugOverlayOptions NothingShown = new() { ShowWireframe = false };

    [TestCase]
    public void NoOptionDrawsNothing()
    {
        var commands = MeshDebugOverlay.Build(IrregularTestMeshes.TwoByTwo(), 1f, NothingShown);

        AssertThat(commands.Count).IsEqual(0);
    }

    [TestCase]
    public void TheWireframeIsFourScaledLinesPerQuad()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var corners = mesh.Quads[0].GetCornerPositions();

        var commands = MeshDebugOverlay.Build(mesh, 2f, new DebugOverlayOptions());

        AssertThat(commands.Count).IsEqual(16);
        var first = (LineCommand)commands[0];
        AssertThat(first.From).IsEqual(corners[0] * 2f);
        AssertThat(first.To).IsEqual(corners[1] * 2f);
        AssertThat(first.Width).IsEqual(1f);
        AssertThat(first.Color).IsEqual(new Color(1, 1, 1, 0.3f));
    }

    [TestCase]
    public void VertexMarkersAreOneCircleEachAndTerrainTypesTintThem()
    {
        var mesh = IrregularTestMeshes.TwoByTwo(terrainType: 3);
        var plain = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { ShowVertexMarkers = true });
        var tinted = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { ShowTerrainTypes = true });

        AssertThat(plain.Count).IsEqual(9);
        AssertThat(plain.All(c => c.Color == new Color(1, 0.5f, 0, 0.8f))).IsTrue();
        AssertThat(tinted.Count).IsEqual(9);
        AssertThat(tinted.All(c => c.Color == MeshDebugOverlay.TerrainColor(3))).IsTrue();
        AssertThat(((CircleCommand)plain[0]).Radius).IsEqual(3f);
    }

    [TestCase]
    public void QuadIdsAreTextAtTheScaledCentroid()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var commands = MeshDebugOverlay.Build(mesh, 3f, NothingShown with { ShowQuadIds = true });

        AssertThat(commands.Count).IsEqual(4);
        var label = (TextCommand)commands[2];
        AssertThat(label.Text).IsEqual("2");
        AssertThat(label.Position).IsEqual(mesh.Quads[2].Centroid * 3f);
    }

    [TestCase]
    public void AdjacencyDrawsEachSharedEdgeOnce()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var commands = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { ShowAdjacency = true });

        // Four quads of a 2x2 grid share four edges
        AssertThat(commands.Count).IsEqual(4);
    }

    [TestCase]
    public void ThePathIsALineAndCircleForEachStepAndALargerCircleAtTheEnd()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var commands = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { HighlightedPath = new[] { 0, 1, 3 } });

        AssertThat(commands.Count).IsEqual(5);
        AssertBool(commands[0] is LineCommand).IsTrue();
        AssertThat(((LineCommand)commands[0]).Width).IsEqual(3f);
        AssertThat(((CircleCommand)commands[1]).Radius).IsEqual(5f);
        AssertThat(((CircleCommand)commands[4]).Radius).IsEqual(7f);
        AssertThat(((CircleCommand)commands[4]).Center).IsEqual(mesh.Quads[3].Centroid);
    }

    [TestCase]
    public void AShortPathOrOneOffTheMeshDrawsNothingForTheMissingCells()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var oneCell = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { HighlightedPath = new[] { 0 } });
        var offMesh = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { HighlightedPath = new[] { 0, 9 } });

        AssertThat(oneCell.Count).IsEqual(0);
        AssertThat(offMesh.Count).IsEqual(0);
    }

    [TestCase]
    public void HighlightedCellsAreFilledPolygonsAndCellsOffTheMeshAreSkipped()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var commands = MeshDebugOverlay.Build(mesh, 2f, NothingShown with { HighlightedCells = new[] { 1, 7 } });

        AssertThat(commands.Count).IsEqual(1);
        var polygon = (PolygonCommand)commands[0];
        AssertThat(polygon.Points).IsEqual(mesh.Quads[1].GetCornerPositions().Select(p => p * 2f).ToArray());
        AssertThat(polygon.Color).IsEqual(new Color(1, 1, 0, 0.4f));
    }

    [TestCase]
    public void ASelectedCellIsFilledAndOutlinedWithFourLines()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();

        var commands = MeshDebugOverlay.Build(mesh, 1f, NothingShown with { SelectedCell = 2 });

        AssertThat(commands.Count).IsEqual(5);
        AssertBool(commands[0] is PolygonCommand).IsTrue();
        AssertThat(((LineCommand)commands[1]).Width).IsEqual(2f);
        AssertThat(((LineCommand)commands[1]).Color).IsEqual(new Color(0, 0.8f, 1, 1f));
    }

    [TestCase]
    public void LayersAreDrawnHighlightsFirstAndQuadIdsLast()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var options = new DebugOverlayOptions
        {
            ShowQuadIds = true, ShowVertexMarkers = true, ShowAdjacency = true,
            HighlightedCells = new[] { 0 }, HighlightedPath = new[] { 0, 1 }
        };

        var kinds = MeshDebugOverlay.Build(mesh, 1f, options).Select(c => c.GetType()).ToList();

        AssertThat(kinds[0]).IsEqual(typeof(PolygonCommand));
        AssertThat(kinds[^1]).IsEqual(typeof(TextCommand));
        AssertThat(kinds.IndexOf(typeof(TextCommand))).IsGreater(kinds.IndexOf(typeof(CircleCommand)));
    }

    [TestCase]
    public void TerrainTypesHaveTheirOwnColourAndUnknownOnesAreMagenta()
    {
        AssertThat(MeshDebugOverlay.TerrainColor(0)).IsEqual(new Color(0.2f, 0.4f, 0.8f, 0.8f));
        AssertThat(MeshDebugOverlay.TerrainColor(5)).IsEqual(new Color(0.6f, 0.3f, 0.1f, 0.8f));
        AssertThat(MeshDebugOverlay.TerrainColor(6)).IsEqual(new Color(1f, 0f, 1f, 0.8f));
    }
}
