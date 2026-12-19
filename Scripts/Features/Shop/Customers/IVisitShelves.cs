using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     What a <see cref="CustomerVisit" /> asks of the shelves and of the stock its customer carries. The engine side
///     answers with points and numbers; the visit never sees a node.
/// </summary>
internal interface IVisitShelves
{
    /// <summary>How many shelf items the customer carries.</summary>
    int CarriedCount { get; }

    /// <summary>Where to stand to reach the level an offer names, or null when it is no longer in the tree.</summary>
    Vector3? ApproachPointFor(string offerId);

    /// <summary>Where the level an offer names lies, or null when it is gone or holds no stock.</summary>
    Vector3? StockedLevelAt(string offerId);

    /// <summary>Takes the level's last item as <paramref name="offer" />. False when it cannot be taken.</summary>
    bool TryTake(ShelfOffer offer);

    /// <summary>Puts everything carried back on its level.</summary>
    void ReturnToSlots();

    /// <summary>Hands everything carried to the basket and returns its offers.</summary>
    IReadOnlyList<ShelfOffer> HandOver();
}
