namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>Builds visit briefings, so the node that sends customers shopping names no concrete planner.</summary>
internal static class VisitBriefings
{
    /// <summary>A briefing with no offer claimed yet.</summary>
    public static IVisitBriefing Create() => new VisitBriefing();
}
