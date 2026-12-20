using CardCleaner.Scripts.Features.Shop.Shelves;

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

    /// <summary>
    ///     Whether an item inside a box is something a product shelf takes: a booster box or a booster. Cards stay in
    ///     the box.
    /// </summary>
    public static bool CountsAsProduct(StockKind kind) => kind is StockKind.Pack or StockKind.Booster;

    /// <summary>
    ///     Whether the container in the restocker's hands is a source: it is, while something in it can be shelved.
    ///     An empty box waits for the player to throw it away.
    /// </summary>
    public static bool CarriedIsSource(int products) => products > 0;
}
