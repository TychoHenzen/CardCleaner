using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// ViewportFraming: the viewport holds the mesh with two scale units of padding on each side and the camera centres it.
/// </summary>
[TestSuite]
public class ViewportFramingTest
{
    [TestCase]
    public void TheViewportIsTheScaledMeshPlusPaddingOnEverySide()
    {
        var framing = ViewportFraming.For((new Vector2(0, 0), new Vector2(10, 4)), 3f);

        // 10 * 3 + 2 * (3 * 2) = 42 wide, 4 * 3 + 12 = 24 high
        AssertThat(framing.Size).IsEqual(new Vector2I(42, 24));
    }

    [TestCase]
    public void TheCameraSitsAtTheScaledCentreOfTheMesh()
    {
        var framing = ViewportFraming.For((new Vector2(-4, 2), new Vector2(6, 8)), 2f);

        AssertThat(framing.CameraCenter).IsEqual(new Vector2(2f, 10f));
    }
}
