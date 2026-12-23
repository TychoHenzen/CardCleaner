namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>
///     Remembers a level's stock count, so it can tell a body leaving from a body arriving and close the gap once.
///     Only a body leaving opens a gap. A lock never closes up: a load locks saved stock seat by seat, possibly out of
///     order, and moving it would undo the saved seats. The card display never closes up either: its cards stay in
///     their places, a gap included.
/// </summary>
public interface ICloseUpTracker
{
    /// <summary>True while the stock moves down into a gap, when its changes are not reported.</summary>
    bool Closing { get; }

    /// <summary>Takes the current count as the one to compare against.</summary>
    void Reset(int count);

    /// <summary>
    ///     Takes a new count. True when the count fell, the shelf closes up and none is queued or under way, so the
    ///     caller queues one close-up.
    /// </summary>
    bool Observe(int count, bool hasPlaces);

    /// <summary>
    ///     Starts the queued close-up. False, with nothing to do, when the level is out of the tree or already
    ///     filled in order.
    /// </summary>
    bool Begin(bool insideTree, bool filledInOrder);

    /// <summary>Completes the close-up with the count it left.</summary>
    void Complete(int count);
}
