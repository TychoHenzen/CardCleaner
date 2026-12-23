using System.Linq;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Tests.Features.CardStacks.Models;

/// <summary>The dome a pile collides with and the straps crossed round a deck.</summary>
[TestSuite]
public class BundleShapesTest
{
    [TestCase]
    public static void TheDomeStandsOnTheOriginAndReachesItsHeightAtTheTop()
    {
        var points = BundleShapes.DomePoints(0.5f, 0.2f);

        AssertThat(points.Length).IsEqual(49);
        AssertThat(points[^1]).IsEqual(new Vector3(0f, 0.2f, 0f));
        AssertThat(points.Min(point => point.Y)).IsEqual(0f);
        AssertThat(points.Max(point => new Vector2(point.X, point.Z).Length())).IsEqualApprox(0.5f, 0.0001f);
        foreach (var point in points)
        {
            var onDome = (point.X * point.X + point.Z * point.Z) / 0.25f + point.Y * point.Y / 0.04f;
            AssertThat(onDome).IsEqualApprox(1f, 0.001f);
        }
    }

    [TestCase]
    public static void TheStrapsGoRoundTheDeckJustOutsideIt()
    {
        var straps = BundleShapes.Straps(new Vector3(0.32f, 0.1f, 0.45f));

        AssertThat(straps.Across.DistanceTo(new Vector3(0.324f, 0.104f, 0.025f))).IsLess(0.0001f);
        AssertThat(straps.Along.DistanceTo(new Vector3(0.025f, 0.104f, 0.454f))).IsLess(0.0001f);
    }
}
