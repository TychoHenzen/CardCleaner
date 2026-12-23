using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>When the wall of an expansion lot opens, and builds the latch that keeps it open.</summary>
public static class LotOpening
{
    /// <summary>A latch that is not open yet.</summary>
    public static IOpenLatch CreateLatch() => new OpenLatch();

    /// <summary>True when the shop already owns the lot as the view connects.</summary>
    public static bool OpensAtStart(IReadOnlySet<string> owned, string lotId) => owned.Contains(lotId);

    /// <summary>True when the lot that was just bought is the one this view shows.</summary>
    public static bool OpensFor(string lotId, string openedId) => lotId == openedId;

    /// <summary>The error for a view with no wall to open.</summary>
    public static string MissingWallMessage(string name) => $"{name} has no SealingWall";

    private sealed class OpenLatch : IOpenLatch
    {
        public bool IsOpen { get; private set; }

        public bool TryOpen()
        {
            if (IsOpen)
                return false;

            IsOpen = true;
            return true;
        }
    }
}
