namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>What a body that reaches a level's board does to it.</summary>
public enum BoardEntry
{
    /// <summary>The shelf never takes this stock, so it is left alone.</summary>
    Ignore,

    /// <summary>The level takes it now, so it is locked into the next free seat.</summary>
    Lock,

    /// <summary>The shelf takes this kind of stock but the level does not now, so it is pushed off.</summary>
    Eject
}
