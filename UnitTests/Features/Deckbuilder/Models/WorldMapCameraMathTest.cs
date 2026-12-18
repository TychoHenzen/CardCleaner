using CardCleaner.Scripts.Features.Deckbuilder.Models;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>Where the world map's 2D camera looks, how far it zooms, and how big its viewport is.</summary>
[TestSuite]
public class WorldMapCameraMathTest
{
    [TestCase]
    public static void ThePreviewLooksAtTheViewportCentre()
    {
        AssertThat(WorldMapCameraMath.PreviewCenter(new Vector2I(640, 360))).IsEqual(new Vector2(320, 180));
    }

    [TestCase]
    public static void TheViewportHoldsTheMapWithAOneTileMarginOnTheFarSides()
    {
        AssertThat(WorldMapCameraMath.ViewportSizeFor(new Vector2I(10, 6), 16)).IsEqual(new Vector2I(176, 112));
    }

    [TestCase]
    public static void ALayerThatDrawsNothingIsNotFitted()
    {
        AssertThat(WorldMapCameraMath.Fit(Vector2.Zero, new Rect2I(0, 0, 0, 0), 16, new Vector2I(100, 100))).IsNull();
    }

    [TestCase]
    public static void TheCameraCentresOnTheDrawnCellsAndZoomsToTheTighterAxis()
    {
        var fit = WorldMapCameraMath.Fit(new Vector2(-8, -8), new Rect2I(1, 2, 10, 4), 16, new Vector2I(320, 320));

        // Centre: layer offset + (1 * 16 + 10 * 16 / 2, 2 * 16 + 4 * 16 / 2) = (-8 + 96, -8 + 64).
        AssertThat(fit!.Value.Center).IsEqual(new Vector2(88, 56));
        // 320 / 160 = 2 across and 320 / 64 = 5 down: the map's width decides.
        AssertThat(fit.Value.Zoom).IsEqual(new Vector2(2, 2));
    }
}
