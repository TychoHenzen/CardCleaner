using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.AutoTiling;

/// <summary>
///     Which neighbor cell sets which bit of the 4-bit masks. North is one cell up, so Y minus one.
/// </summary>
[TestSuite]
public class NeighborBitmaskGeometryTest
{
    private static readonly Vector2I Center = new(5, 5);

    [TestCase(6, 4, 1)] // north east
    [TestCase(6, 6, 2)] // south east
    [TestCase(4, 6, 4)] // south west
    [TestCase(4, 4, 8)] // north west
    [TestCase(5, 4, 0)] // north is not a corner
    public static void ACornerMaskCountsOnlyTheDiagonalNeighbors(int x, int y, int expected)
    {
        var neighbor = new Vector2I(x, y);

        AssertInt(NeighborBitmaskCorner.Compute(Center, cell => cell == neighbor)).IsEqual(expected);
    }

    [TestCase(5, 4, 1)] // north
    [TestCase(6, 5, 2)] // east
    [TestCase(5, 6, 4)] // south
    [TestCase(4, 5, 8)] // west
    [TestCase(6, 4, 0)] // north east is not an edge
    public static void AnEdgeMaskCountsOnlyTheStraightNeighbors(int x, int y, int expected)
    {
        var neighbor = new Vector2I(x, y);

        AssertInt(NeighborBitmask.Compute(Center, cell => cell == neighbor)).IsEqual(expected);
    }
}
