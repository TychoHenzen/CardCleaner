namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>What the restocker's hands do when asked to take a container.</summary>
public enum TakeVerdict
{
    /// <summary>The hands cannot take it.</summary>
    Refuse,

    /// <summary>It is in the hands already, so nothing is done.</summary>
    AlreadyHeld,

    /// <summary>Free it from its seat and carry it.</summary>
    Take,
}

/// <summary>When the restocker's hands may take a container.</summary>
public static class HandsRule
{
    /// <summary>
    ///     A container already in the hands is held. Otherwise the hands must be empty and the container still in the
    ///     world, unopened and not held by the player.
    /// </summary>
    public static TakeVerdict Take(bool isCarried, bool handsFull, bool alive, bool opened, bool held)
    {
        if (isCarried)
            return TakeVerdict.AlreadyHeld;
        return handsFull || !alive || opened || held ? TakeVerdict.Refuse : TakeVerdict.Take;
    }
}
