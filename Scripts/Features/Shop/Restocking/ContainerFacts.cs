namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>What the scan read off one container, for <see cref="RestockClassifier" /> to judge.</summary>
public readonly record struct ContainerFacts(
    bool Opened,
    bool Held,
    bool InHand,
    int Products,
    ContainerSeat Seat,
    bool Frozen,
    bool NearShelf);
