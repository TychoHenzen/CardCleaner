using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     Sends a fresh customer shopping: reads the shelf offers and browse points off the tree, has a
///     <see cref="IVisitBriefing" /> plan the visit, and applies the brief to the customer and its figure. The claims
///     are released when the customer finishes.
/// </summary>
internal sealed class CustomerBriefing
{
    private readonly IVisitBriefing _briefing = VisitBriefings.Create();
    private readonly Func<SceneTree> _tree;
    private readonly Func<IRandom> _random;

    /// <param name="tree">The tree whose shelves the customers shop at.</param>
    /// <param name="random">The random source for wishes, rolls and the payment method.</param>
    public CustomerBriefing(Func<SceneTree> tree, Func<IRandom> random) => (_tree, _random) = (tree, random);

    /// <summary>Offers currently claimed by customers on their way to buy them.</summary>
    public int ClaimedCount => _briefing.ClaimedCount;

    public void Send(Customer customer, Vector3 counter, Vector3 exit)
    {
        var offers = new ShelfOfferIndex(_tree());
        var brief = _briefing.Draw(offers.Collect(), offers.BrowsePoints, customer.Figure?.LookCount ?? 0, _random());
        customer.Method = brief.Method;
        if (brief.Look is { } look)
            customer.Figure?.Wear(look);

        customer.Finished += _ => _briefing.Release(brief.Claims);
        customer.Begin(brief.Plan, offers, counter, exit, brief.Browse);
    }
}
