namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The kinds of store a click can aim at, each with its own take policy and free space. A level of a shelf is
///     one kind per piece of furniture, so a prompt names the furniture by the name the player bought it under:
///     <see cref="ShelfLevel" /> is a level of a product shelf, and <see cref="CardTable" /> and
///     <see cref="StorageRack" /> are the levels of the other two (<see cref="ItemTransfer.IsShelf" /> is true for all
///     three, and they move items by one rule).
/// </summary>
public enum StoreKind
{
    Pile,
    Deck,
    ShelfLevel,
    OpenBox,
    CardTable,
    StorageRack
}
