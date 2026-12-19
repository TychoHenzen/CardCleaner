namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>Judges whether a container is stock the restocker may fetch, and from where.</summary>
public static class RestockClassifier
{
    /// <summary>
    ///     True: locked on a storage rack. False: loose near a shelf. Null: not restockable, because it is open, held
    ///     by the player, in the restocker's hand, empty of products, on any other seat, frozen in place, or too far
    ///     from every shelf.
    /// </summary>
    public static bool? Classify(ContainerFacts facts)
    {
        if (facts.Opened || facts.Held || facts.InHand || facts.Products == 0)
            return null;
        if (facts.Seat != ContainerSeat.None)
            return facts.Seat == ContainerSeat.StorageRack ? true : null;
        if (facts.Frozen)
            return null;
        return facts.NearShelf ? false : null;
    }
}
