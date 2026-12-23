using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     Briefs fresh customers: plans a visit against the shelf offers no other customer has claimed, and takes the
///     claims back when the customer finishes. <see cref="VisitBriefings" /> builds one.
/// </summary>
internal interface IVisitBriefing
{
    /// <summary>Offers currently claimed by customers on their way to buy them.</summary>
    int ClaimedCount { get; }

    /// <summary>
    ///     Plans and claims one visit. The draws come in a fixed order, so no draw of an earlier customer changes: the
    ///     wish and the plan, the payment method, then the look (only when <paramref name="lookCount" /> is above 0).
    /// </summary>
    VisitBrief Draw(
        IReadOnlyList<ShelfOffer> offers, Func<IReadOnlyList<Vector3>> browsePoints, int lookCount, IRandom rng);

    /// <summary>Gives back the offers a finished customer had claimed.</summary>
    void Release(IReadOnlyList<string> claims);
}
