using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Hand.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>The decisions of a shelf level: where a person stands, what an aim hits, what a landing body
/// does.</summary>
public static class ShelfLevelRules
{
    /// <summary>How far in front of a level a customer or the restocker stands to reach it.</summary>
    public const float StandMeters = 0.8f;

    /// <summary>
    ///     Where a person stands to reach a level: in front of its shelf (the shelf's -Z), on the floor the shelf
    ///     stands on. The level's own position lies inside its shelf at its board's height, where no walk can end.
    /// </summary>
    public static Vector3 StandPoint(Vector3 level, Vector3 shelfBackwards, float shelfFloorY)
    {
        var point = level - shelfBackwards * StandMeters;
        return new Vector3(point.X, shelfFloorY, point.Z);
    }

    /// <summary>
    ///     The part of the level a point lies over: its stock when the seat nearest it holds anything, else free
    ///     space. The seats are the level's, as their stock positions and whether each holds a card.
    /// </summary>
    public static AimPart PartAt(IEnumerable<(Vector3 Position, bool HasCards)> seats, Vector3 point)
    {
        var nearest = seats.OrderBy(seat => Flat(seat.Position - point).LengthSquared()).FirstOrDefault();
        return nearest.HasCards ? AimPart.Stock : AimPart.Space;
    }

    /// <summary>What a body that entered a seat's trigger does: left alone, locked in, or pushed off.</summary>
    public static BoardEntry OnEntry(ShelfKind kind, StockKind? stock, bool isFreeStock, bool levelTakes)
    {
        if (stock is not { } entered || !ShelfPlacementRule.Accepts(kind, entered) || !isFreeStock)
            return BoardEntry.Ignore;

        return levelTakes ? BoardEntry.Lock : BoardEntry.Eject;
    }

    /// <summary>
    ///     Whether a level takes one more of what it holds, or anything its shelf takes while empty. A level that
    ///     holds stock has room when a seat takes one more of it; an empty level when any seat has capacity.
    /// </summary>
    public static bool HasRoom(bool holdsStock, bool aSeatTakesOneMore, bool aSeatHasCapacity) =>
        holdsStock ? aSeatTakesOneMore : aSeatHasCapacity;

    /// <summary>No seat with room comes before a seat that holds anything.</summary>
    public static bool IsFilledInOrder(IEnumerable<(bool HasCards, bool HasRoom)> seats)
    {
        var room = false;
        foreach (var (hasCards, hasRoom) in seats)
        {
            if (room && hasCards)
                return false;
            room |= hasRoom;
        }

        return true;
    }

    private static Vector3 Flat(Vector3 offset) => new(offset.X, 0f, offset.Z);
}
