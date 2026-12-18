using System.Linq;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// FogMeshPlan and FogPalette: which quads the fog overlay draws, in what world position and with what alpha.
/// </summary>
[TestSuite]
public class IrregularMeshFogPlanTest
{
    private static readonly IrregularMeshNs.FogPalette Palette = new(
        new Color(0, 0, 0, 0.9f), new Color(0, 0, 0, 0.5f), new Color(0, 0, 0, 0f));

    private IrregularMeshNs.IrregularMesh _mesh = null!;
    private IrregularMeshNs.IrregularMeshFogOfWar _fog = null!;

    [BeforeTest]
    public void Setup()
    {
        _mesh = IrregularTestMeshes.TwoByTwo();
        _fog = new IrregularMeshNs.IrregularMeshFogOfWar(new IrregularMeshNs.IrregularMeshMapData(_mesh));
    }

    private static HashSet<int> Cells(params int[] cellIds) => new(cellIds);

    [TestCase]
    public void ThePaletteGivesEachStateItsColourAndAlpha()
    {
        AssertThat(Palette.ColorOf(FogState.Hidden)).IsEqual(Palette.Hidden);
        AssertThat(Palette.ColorOf(FogState.Revealed)).IsEqual(Palette.Revealed);
        AssertThat(Palette.ColorOf(FogState.Visible)).IsEqual(Palette.Visible);
        AssertThat(Palette.AlphaOf(FogState.Revealed)).IsEqual(0.5f);
    }

    [TestCase]
    public void HardEdgesDrawOnlyTheCellsWithVisibleFog()
    {
        _fog.UpdateVisibility(Cells(0, 1), Cells(0));

        var vertices = IrregularMeshNs.FogMeshPlan.Build(_mesh, _fog, Palette, 1f, Vector2.Zero, false);

        // Cell 0 is visible and clear, so only cells 1 (revealed), 2 and 3 (hidden) draw: three quads
        AssertThat(vertices.Count).IsEqual(18);
        AssertThat(vertices[0].Color).IsEqual(Palette.Revealed);
        AssertThat(vertices[6].Color).IsEqual(Palette.Hidden);
    }

    [TestCase]
    public void SmoothEdgesDrawEveryCell()
    {
        _fog.UpdateVisibility(Cells(0), Cells(0));

        var vertices = IrregularMeshNs.FogMeshPlan.Build(_mesh, _fog, Palette, 1f, Vector2.Zero, true);

        AssertThat(vertices.Count).IsEqual(24);
    }

    [TestCase]
    public void ACornerTakesTheAverageAlphaOfTheCellsSharingIt()
    {
        _fog.UpdateVisibility(Cells(0), Cells(0));
        var corner = _mesh.Quads[0].GetSortedCorners()[2];
        var expected = corner.AdjacentQuadIds.Average(id => Palette.AlphaOf(_fog.GetFogState(id)));

        var vertices = IrregularMeshNs.FogMeshPlan.Build(_mesh, _fog, Palette, 1f, Vector2.Zero, true);

        AssertThat(vertices[2].Position).IsEqual(corner.Position);
        AssertThat(vertices[2].Color.A).IsEqualApprox(expected, 0.0001f);
        AssertThat(expected).IsGreater(0f);
    }

    [TestCase]
    public void CornersAreScaledAndOffsetIntoWorldSpace()
    {
        var corners = _mesh.Quads[0].GetCornerPositions();

        var vertices = IrregularMeshNs.FogMeshPlan.Build(_mesh, _fog, Palette, 2f, new Vector2(10, 20), false);

        AssertThat(vertices[0].Position).IsEqual(corners[0] * 2f + new Vector2(10, 20));
        AssertThat(vertices[2].Position).IsEqual(corners[2] * 2f + new Vector2(10, 20));
    }
}
