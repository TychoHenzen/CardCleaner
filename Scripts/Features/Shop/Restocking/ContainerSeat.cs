namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>Where a container sits, as the restocker's scan tells it.</summary>
public enum ContainerSeat
{
    /// <summary>On no seat: loose in the world.</summary>
    None,

    /// <summary>On a seat of a level that belongs to a storage rack.</summary>
    StorageRack,

    /// <summary>On any other seat: a sales shelf, a hand, a tray.</summary>
    Elsewhere,
}
