using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>The quad that shows the world map viewport: its corners, texture coordinates and triangles.</summary>
[TestSuite]
public class ScreenQuadTest
{
    [TestCase]
    public static void TheCornersRunBottomLeftToTopLeftAroundTheOrigin()
    {
        AssertThat(ScreenQuad.Vertices(2f, 1f)).ContainsExactly(
            new Vector3(-2, -1, 0), new Vector3(2, -1, 0), new Vector3(2, 1, 0), new Vector3(-2, 1, 0));
    }

    [TestCase]
    public static void TheTextureIsUpRightWayRound()
    {
        AssertThat(ScreenQuad.Uvs()).ContainsExactly(
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0));
    }

    [TestCase]
    public static void TwoTrianglesMakeTheQuadAndEveryNormalFacesTheCamera()
    {
        AssertThat(ScreenQuad.Indices()).ContainsExactly(0, 1, 2, 0, 2, 3);
        AssertThat(ScreenQuad.Normals()).HasSize(4);
        AssertThat(ScreenQuad.Normals().All(normal => normal == Vector3.Forward)).IsTrue();
    }
}
