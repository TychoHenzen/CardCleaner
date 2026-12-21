using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     How many of an item, as a record, a hand that holds <c>count</c> items with <c>room</c> places left takes: the
///     rule <see cref="HandItems{T}" /> applies to bodies. A booster box or a cardboard box goes only into an empty
///     hand and is then its only item; a card or a booster pack takes one place while there is room.
/// </summary>
public static class HandRoom
{
    public static int For(StoredItem item, int count, int room) =>
        item switch
        {
            StoredBox or StoredContainer { Kind: CardContainerKind.Pack } => count == 0 ? 1 : 0,
            StoredCard or StoredContainer => room,
            _ => 0
        };

    /// <summary>
    ///     As <see cref="For(StoredItem, int, int)" />, but none while the hand is <paramref name="busy" />.
    /// </summary>
    public static int For(StoredItem item, bool busy, int count, int room) => busy ? 0 : For(item, count, room);
}
