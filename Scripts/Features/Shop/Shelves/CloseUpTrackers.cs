namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>Builds close-up trackers, so a level holds an <see cref="ICloseUpTracker" /> and never names the
/// class.</summary>
public static class CloseUpTrackers
{
    /// <summary>A tracker that has seen no stock.</summary>
    public static ICloseUpTracker Create() => new CloseUpTracker();
}
