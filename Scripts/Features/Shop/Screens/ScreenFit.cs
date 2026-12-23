using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>Where the PC desktop sits in the window: scaled to fit, centred, with bars where the aspect
/// differs.</summary>
public static class ScreenFit
{
    /// <summary>
    ///     Maps a window position to the SubViewport pixel drawn there when the SubViewport is scaled to fit the
    ///     window and centred. Returns false for a position on the bars beside or above the drawn screen.
    /// </summary>
    public static bool TryMapToPixel(Vector2 position, Vector2 windowSize, Vector2 viewportSize, out Vector2 pixel)
    {
        pixel = Vector2.Zero;
        if (viewportSize.X <= 0f || viewportSize.Y <= 0f || windowSize.X <= 0f || windowSize.Y <= 0f)
            return false;

        float scale = FitScale(windowSize, viewportSize);
        Vector2 offset = (windowSize - viewportSize * scale) / 2f;
        pixel = (position - offset) / scale;
        return pixel.X >= 0f && pixel.Y >= 0f && pixel.X <= viewportSize.X && pixel.Y <= viewportSize.Y;
    }

    /// <summary>How many window pixels one SubViewport pixel takes.</summary>
    public static float FitScale(Vector2 windowSize, Vector2 viewportSize) =>
        CoreMath.Min(windowSize.X / viewportSize.X, windowSize.Y / viewportSize.Y);

    /// <summary>True when fading in takes time: a positive length, with a backdrop to fade, in the tree.</summary>
    public static bool FadesIn(float fadeSeconds, bool hasBackdrop, bool insideTree) =>
        hasBackdrop && fadeSeconds > 0f && insideTree;

    /// <summary>True for a key the desktop gets. The close action stays with the terminal.</summary>
    public static bool ForwardsKey(bool isCloseAction) => !isCloseAction;

    /// <summary>The CanvasLayer of the overlay: above the HUD and below the pause menu (layer 10).</summary>
    public const int OverlayLayer = 8;
}
