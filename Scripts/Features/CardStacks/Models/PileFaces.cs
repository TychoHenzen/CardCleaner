using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>Which faces a pile adds and frees to show its newest cards, and the size of the mound under them.</summary>
public static class PileFaces
{
    /// <summary>A pile draws only its newest this many cards; older ones lie inside the mound.</summary>
    // About 0.65 ms a frame per pile, whatever its size (PileFrameCostProbe, see docs/FEATURES.md). ASSUMPTION
    // (Medium): a shop holds only a few piles; nothing caps the count, and 9 piles take over a third of a 60 fps frame.
    public const int FacesShown = 64;

    // The mound sits a little inside the dome the cards lie on, so it never shows through them.
    private const float CoreShare = 0.95f;

    /// <summary>The radius and height of the mound of a pile of <paramref name="count" /> cards.</summary>
    public static (float Radius, float Height) Mound(int count) =>
        (CardBundleRules.PileRadius(count) * CoreShare, CardBundleRules.PileHeight(count) * CoreShare);

    /// <summary>
    ///     The shown faces (by card index, in join order) to free once the pile holds <paramref name="count" />
    ///     cards: those of cards that left, or dropped out of the newest <see cref="FacesShown" />.
    /// </summary>
    public static IReadOnlyList<int> Gone(IEnumerable<int> shown, int count) =>
        shown.Where(index => index < First(count) || index >= count).ToList();

    /// <summary>The indices of the newest cards that have no face yet, oldest first.</summary>
    public static IReadOnlyList<int> Missing(IEnumerable<int> shown, int count)
    {
        var have = shown.ToHashSet();
        return Enumerable.Range(First(count), count - First(count)).Where(index => !have.Contains(index)).ToList();
    }

    private static int First(int count) => count > FacesShown ? count - FacesShown : 0;
}
