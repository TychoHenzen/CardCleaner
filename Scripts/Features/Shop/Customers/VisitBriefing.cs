using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Checkout;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     Briefs fresh customers: plans a visit against the shelf offers no other customer has claimed, claims the
///     offers it buys, picks the payment method and the look, and hands out the browse points in turn. The claims
///     are released when the customer finishes. It takes the offers as a list and names no node.
/// </summary>
internal sealed class VisitBriefing : IVisitBriefing
{
    private readonly HashSet<string> _claimed = new(StringComparer.Ordinal);
    private int _browseTurn;

    /// <summary>Offers currently claimed by customers on their way to buy them.</summary>
    public int ClaimedCount => _claimed.Count;

    /// <summary>
    ///     Plans and claims one visit. The draws come in a fixed order, so no draw of an earlier customer changes: the
    ///     wish and the plan, the payment method, then the look (only when <paramref name="lookCount" /> is above 0).
    /// </summary>
    public VisitBrief Draw(
        IReadOnlyList<ShelfOffer> offers, Func<IReadOnlyList<Vector3>> browsePoints, int lookCount, IRandom rng)
    {
        var plan = ShoppingPlanner.Plan(offers, _claimed, ShoppingPlanner.DrawWish(rng), rng);
        // ASSUMPTION (Low): about half of the customers pay by card; the draw comes after the plan draws so the plan
        // of each customer is unchanged.
        var method = rng.RandiRange(0, 1) == 0 ? PaymentMethod.Card : PaymentMethod.Cash;
        // ASSUMPTION (Low): the look is drawn last for the same reason, so it changes no earlier draw.
        var look = lookCount > 0 ? rng.RandiRange(0, lookCount - 1) : (int?)null;
        var claims = plan.Where(pick => pick.Outcome.Buys).Select(pick => pick.Offer.OfferId).ToList();
        _claimed.UnionWith(claims);
        return new VisitBrief(plan, method, look, plan.Count == 0 ? NextBrowsePoint(browsePoints()) : null, claims);
    }

    /// <summary>Gives back the offers a finished customer had claimed.</summary>
    public void Release(IReadOnlyList<string> claims) => _claimed.ExceptWith(claims);

    // ASSUMPTION (Low): customers with nothing to buy take the shelf slots in turn rather than a random one, so
    // the plan draws of later customers stay what they were before browsing existed.
    private Vector3? NextBrowsePoint(IReadOnlyList<Vector3> points) =>
        points.Count == 0 ? null : points[_browseTurn++ % points.Count];
}
