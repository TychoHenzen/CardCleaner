using System;
using CardCleaner.Scripts.Features.Shop.Screens;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Screens;

[TestSuite]
public class ScreenFitTest
{
    private static readonly Vector2 Viewport = new(1280f, 720f);
    private const float Tolerance = 0.01f;

    [TestCase]
    public void SameSizeWindowMapsOneToOne()
    {
        bool hit = ScreenFit.TryMapToPixel(new Vector2(100f, 200f), Viewport, Viewport, out Vector2 pixel);

        AssertThat(hit).IsTrue();
        AssertThat(IsNear(pixel, new Vector2(100f, 200f))).IsTrue();
    }

    [TestCase]
    public void LargerWindowScalesDown()
    {
        bool hit = ScreenFit.TryMapToPixel(
            new Vector2(1920f, 1080f), new Vector2(1920f, 1080f), Viewport, out Vector2 pixel);

        AssertThat(hit).IsTrue();
        AssertThat(IsNear(pixel, Viewport)).IsTrue();
    }

    [TestCase]
    public void TallerWindowLetterboxesAboveAndBelow()
    {
        // A 1280 x 1024 window draws the 1280 x 720 screen between 152 px bars.
        var window = new Vector2(1280f, 1024f);

        bool top = ScreenFit.TryMapToPixel(new Vector2(640f, 152f), window, Viewport, out Vector2 topPixel);
        bool bar = ScreenFit.TryMapToPixel(new Vector2(640f, 100f), window, Viewport, out _);

        AssertThat(top).IsTrue();
        AssertThat(IsNear(topPixel, new Vector2(640f, 0f))).IsTrue();
        AssertThat(bar).IsFalse();
    }

    [TestCase]
    public void WiderWindowPillarboxesLeftAndRight()
    {
        // A 1920 x 720 window draws the screen between 320 px bars.
        var window = new Vector2(1920f, 720f);

        bool left = ScreenFit.TryMapToPixel(new Vector2(320f, 360f), window, Viewport, out Vector2 leftPixel);
        bool bar = ScreenFit.TryMapToPixel(new Vector2(1700f, 360f), window, Viewport, out _);

        AssertThat(left).IsTrue();
        AssertThat(IsNear(leftPixel, new Vector2(0f, 360f))).IsTrue();
        AssertThat(bar).IsFalse();
    }

    [TestCase]
    public void EmptyViewportMapsToNone()
    {
        bool hit = ScreenFit.TryMapToPixel(new Vector2(640f, 360f), Viewport, Vector2.Zero, out _);

        AssertThat(hit).IsFalse();
    }

    [TestCase]
    public void TheFitScaleIsTheSmallerWindowToScreenRatio()
    {
        AssertThat(ScreenFit.FitScale(new Vector2(1920f, 720f), Viewport)).IsEqual(1f);
        AssertThat(ScreenFit.FitScale(new Vector2(2560f, 1440f), Viewport)).IsEqual(2f);
    }

    [TestCase]
    public void AFadeNeedsALengthABackdropAndTheTree()
    {
        AssertThat(ScreenFit.FadesIn(0.35f, true, true)).IsTrue();
        AssertThat(ScreenFit.FadesIn(0f, true, true)).IsFalse();
        AssertThat(ScreenFit.FadesIn(0.35f, false, true)).IsFalse();
        AssertThat(ScreenFit.FadesIn(0.35f, true, false)).IsFalse();
    }

    [TestCase]
    public void EveryKeyButTheCloseActionGoesToTheDesktop()
    {
        AssertThat(ScreenFit.ForwardsKey(false)).IsTrue();
        AssertThat(ScreenFit.ForwardsKey(true)).IsFalse();
    }

    [TestCase]
    public void TheCameraMovesOnlyFromALivePlayerCameraWithTheScreenCameraInTheTree()
    {
        AssertThat(ScreenFocus.CanMove(true, true, true)).IsTrue();
        AssertThat(ScreenFocus.CanMove(false, false, true)).IsFalse();
        AssertThat(ScreenFocus.CanMove(true, false, true)).IsFalse();
        AssertThat(ScreenFocus.CanMove(true, true, false)).IsFalse();
    }

    [TestCase]
    public void AMisplacedLinkNamesItself()
    {
        AssertThat(ScreenFocus.MisplacedMessage("Link")).Contains("Link").Contains("ScreenTerminal");
    }

    private static bool IsNear(Vector2 actual, Vector2 expected) =>
        Math.Abs(actual.X - expected.X) < Tolerance && Math.Abs(actual.Y - expected.Y) < Tolerance;
}
