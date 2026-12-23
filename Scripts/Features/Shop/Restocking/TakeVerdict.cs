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
