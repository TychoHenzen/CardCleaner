namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>Builds the clock of a booster opening. The reveal holds it as <see cref="IRevealTimeline" />.</summary>
public static class RevealTimelines
{
    /// <summary>A clock for a booster with <paramref name="cards" /> cards.</summary>
    public static IRevealTimeline Create(int cards) => new RevealTimeline(cards);
}
