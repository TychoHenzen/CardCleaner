using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// SolidColorMeshBuilder: the debug mesh has two triangles per quad, tinted by how many corners are filled.
/// </summary>
[TestSuite]
public class SolidColorMeshBuilderTest
{
    [TestCase]
    public void EveryQuadGetsTwoTrianglesOfSixVertices()
    {
        var vertices = SolidColorMeshBuilder.Build(IrregularTestMeshes.TwoByTwo());

        AssertThat(vertices.Count).IsEqual(24);
    }

    [TestCase]
    public void AMeshWithNoQuadsHasNoVertices()
    {
        var vertices = SolidColorMeshBuilder.Build(new Scripts.Features.Worldgen.IrregularMesh.IrregularMesh());

        AssertThat(vertices.Count).IsEqual(0);
    }

    [TestCase]
    public void TheTrianglesAreSwSeNeAndSwNeNw()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var corners = mesh.Quads[0].GetCornerPositions();

        var vertices = SolidColorMeshBuilder.Build(mesh);

        AssertThat(vertices[0].Position).IsEqual(corners[0]);
        AssertThat(vertices[1].Position).IsEqual(corners[1]);
        AssertThat(vertices[2].Position).IsEqual(corners[2]);
        AssertThat(vertices[3].Position).IsEqual(corners[0]);
        AssertThat(vertices[4].Position).IsEqual(corners[2]);
        AssertThat(vertices[5].Position).IsEqual(corners[3]);
    }

    [TestCase]
    public void AQuadWithFilledCornersTakesTheColourOfItsFilledCount()
    {
        var mesh = IrregularTestMeshes.TwoByTwo();
        var bitmask = mesh.Quads[0].ComputeCorner16Bitmask();

        var vertices = SolidColorMeshBuilder.Build(mesh);

        AssertThat(bitmask).IsEqual(15);
        AssertThat(vertices[0].Color).IsEqual(new Color(0.18f, 0.31f, 0.09f));
    }

    [TestCase]
    public void TheColourDarkensWithEachFilledCorner()
    {
        AssertThat(SolidColorMeshBuilder.GetBitmaskColor(0)).IsEqual(new Color(0.91f, 0.86f, 0.77f));
        AssertThat(SolidColorMeshBuilder.GetBitmaskColor(1)).IsEqual(new Color(0.49f, 0.70f, 0.26f));
        AssertThat(SolidColorMeshBuilder.GetBitmaskColor(0b0101)).IsEqual(new Color(0.33f, 0.55f, 0.18f));
        AssertThat(SolidColorMeshBuilder.GetBitmaskColor(0b0111)).IsEqual(new Color(0.20f, 0.41f, 0.12f));
        AssertThat(SolidColorMeshBuilder.GetBitmaskColor(0b1111)).IsEqual(new Color(0.18f, 0.31f, 0.09f));
    }
}
