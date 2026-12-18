using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// <see cref="IrregularMeshPreview"/>: the inspector reset button (a changed property reverts to its default, on a
/// node outside the tree whose editor-only _Ready never runs), and the wiring to its plain classes (in the tree, it
/// renders the mesh its exports describe at the scale they give, and its draw runs).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class IrregularMeshPreviewTest
{
    private const int DefaultRings = 6;

    private const int Rings = 3;
    private const float HexRadius = 1.5f;
    private const float MergeProbability = 0.4f;
    private const int Relaxation = 2;
    private const int Seed = 4242;
    private const int Islands = 3;
    private const float VisualScale = 40f;

    [TestCase]
    public void ChangedRingsRevertsToItsDefault()
    {
        var preview = AutoFree(new IrregularMeshPreview())!;
        AssertThat(preview.Rings).IsEqual(DefaultRings);
        preview.Rings = 9;

        AssertBool(preview._PropertyCanRevert(nameof(IrregularMeshPreview.Rings))).IsTrue();
        preview.Rings = preview._PropertyGetRevert(nameof(IrregularMeshPreview.Rings)).AsInt32();

        AssertThat(preview.Rings).IsEqual(DefaultRings);
    }

    [TestCase]
    public void PropertyWithoutDefaultCannotRevert()
    {
        var preview = AutoFree(new IrregularMeshPreview())!;

        AssertBool(preview._PropertyCanRevert("ShowVertices")).IsFalse();
    }

    [TestCase]
    public async Task InTheTreeItRendersTheMeshItsExportsDescribeAtTheirScale()
    {
        var draws = 0;
        var preview = new IrregularMeshPreview
        {
            Rings = Rings,
            HexRadius = HexRadius,
            MergeProbability = MergeProbability,
            RelaxationIterations = Relaxation,
            Seed = Seed,
            NumIslands = Islands,
            VisualScale = VisualScale,
            UseSolidColors = true,
        };
        preview.Draw += () => draws++;
        AddNode(preview);
        await BoundedWait.ProcessFrames(3);

        var expectedMesh = IrregularMeshPreviewGeneration.Generate(
            Rings, HexRadius, MergeProbability, Relaxation, Seed, Islands).Mesh;
        var expectedRenderer = AddNode(new IrregularTerrainRenderer());
        expectedRenderer.RenderTerrainSolid(expectedMesh);

        var renderer = preview.GetChild<IrregularTerrainRenderer>(0);
        var rendered = (ArrayMesh)renderer.GetChild<MeshInstance2D>(0).Mesh;
        var expected = (ArrayMesh)expectedRenderer.GetChild<MeshInstance2D>(0).Mesh;

        AssertThat(rendered.SurfaceGetArrayLen(0)).IsEqual(expected.SurfaceGetArrayLen(0));
        AssertThat(renderer.VariantSeed).IsEqual(Seed);
        AssertThat(renderer.Scale).IsEqual(new Vector2(VisualScale, -VisualScale));
        AssertThat(draws).IsGreater(0);
    }
}
