using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>Where a grid cell sits on the world map's canvas, shared by the fog, tint, markers and player.</summary>
[TestSuite]
public class TileGeometryTest
{
    [TestCase]
    public static void ACellIsDrawnAtItsCentre()
    {
        AssertThat(TileGeometry.CellCenter(new Vector2I(2, 3), 16)).IsEqual(new Vector2(40, 56));
    }

    [TestCase]
    public static void ACentreMapsBackToItsCellEvenWhenItDriftsABit()
    {
        AssertThat(TileGeometry.CellAtCenter(new Vector2(40, 56), 16)).IsEqual(new Vector2I(2, 3));
        AssertThat(TileGeometry.CellAtCenter(new Vector2(41.5f, 54.5f), 16)).IsEqual(new Vector2I(2, 3));
    }

    [TestCase]
    public static void TheIndexOfACellIsTheFirstCentreThatBelongsToIt()
    {
        var centers = new[] { new Vector2(8, 8), new Vector2(24, 8), new Vector2(24, 8) };

        AssertThat(TileGeometry.IndexOfCell(centers, new Vector2I(1, 0), 16)).IsEqual(1);
        AssertThat(TileGeometry.IndexOfCell(centers, new Vector2I(5, 5), 16)).IsEqual(-1);
    }
}
