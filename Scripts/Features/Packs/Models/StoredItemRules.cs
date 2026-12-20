namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     Which bodies in the world a cardboard box keeps and moves as records, decided over what a body is: a card, a
///     container of some kind, and whether the container is still whole.
/// </summary>
public static class StoredItemRules
{
    /// <summary>
    ///     The shape a box keeps a body in, or null when it keeps none: a card, or a booster pack or booster box that
    ///     is <paramref name="whole" /> (sealed, shut and built from a scene file). A cardboard box is never kept.
    /// </summary>
    public static ItemShape? ShapeOf(bool isCard, CardContainerKind? kind, bool whole)
    {
        if (isCard)
            return ItemShape.Card;

        return kind switch
        {
            CardContainerKind.Booster when whole => ItemShape.Booster,
            CardContainerKind.Pack when whole => ItemShape.Pack,
            _ => null
        };
    }

    /// <summary>
    ///     Whether the transfer rule moves a body as a record: what <see cref="ShapeOf" /> accepts, and a sealed
    ///     cardboard box built from a scene file, which no other box keeps.
    /// </summary>
    public static bool IsRecorded(bool isCard, CardContainerKind? kind, bool whole, bool sealedBox) =>
        ShapeOf(isCard, kind, whole) != null || kind == CardContainerKind.Box && sealedBox;

    /// <summary>A container is whole while it is not opened, its flaps are shut and a scene file built it.</summary>
    public static bool IsWhole(bool opened, bool lidOpen, bool hasSceneFile) => !opened && !lidOpen && hasSceneFile;
}
