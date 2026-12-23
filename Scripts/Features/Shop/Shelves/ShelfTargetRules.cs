using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>The fixed values and decisions of a shelf level's click target.</summary>
public static class ShelfTargetRules
{
    /// <summary>Layer 3, in the InteractionSystem mask.</summary>
    public const uint InteractableLayerBit = 4;

    /// <summary>Metres from which the aim picks a target.</summary>
    public const float StockReach = 4.5f;

    /// <summary>How far below a seat's origin its target reaches, so the stock lying on the board is covered.</summary>
    public const float SurfaceMargin = 0.05f;

    /// <summary>The material that highlights the aimed target.</summary>
    public const string HighlightMaterialPath = "res://Data/Ui/AimHighlightMaterial.tres";

    /// <summary>The node name of the target of a level, or of one place of it.</summary>
    public static string TargetName(string levelName, string? seatName) =>
        seatName == null ? $"{levelName}Target" : $"{levelName}{seatName}Target";

    /// <summary>The error for a target whose seats have no box trigger.</summary>
    public static string NoTriggerMessage(string name) =>
        $"{name} has no seat with a box trigger, so it gets no click target";

    /// <summary>What the target covers holds stock or can take some: its place, or its whole level.</summary>
    public static bool HoldsOrHasRoom(bool isPlace, bool seatHasCards, bool seatHasRoom, int levelCount,
        bool levelHasRoom) =>
        isPlace ? seatHasCards || seatHasRoom : levelCount > 0 || levelHasRoom;

    /// <summary>The layer the target sits on: the interaction layer while it is open, none otherwise.</summary>
    public static uint LayerFor(bool levelValid, bool visibleInTree, bool holdsOrHasRoom) =>
        levelValid && visibleInTree && holdsOrHasRoom ? InteractableLayerBit : 0;

    /// <summary>
    ///     A seat's trigger box in the level's frame: its eight corners, grown down to a little below the seat's
    ///     origin where the stock lies.
    /// </summary>
    public static Aabb SeatBox(Transform3D toLevel, Transform3D shapeGlobal, Vector3 boxSize,
        Vector3 seatGlobalPosition)
    {
        var half = boxSize / 2f;
        var toBox = toLevel * shapeGlobal;
        var corners = from x in new[] { -half.X, half.X }
            from y in new[] { -half.Y, half.Y }
            from z in new[] { -half.Z, half.Z }
            select toBox * new Vector3(x, y, z);
        var seatBox = corners.Aggregate(new Aabb(toBox.Origin, Vector3.Zero), (b, c) => b.Expand(c));
        var surface = (toLevel * seatGlobalPosition).Y - SurfaceMargin;
        return surface < seatBox.Position.Y
            ? seatBox.Expand(new Vector3(seatBox.Position.X, surface, seatBox.Position.Z))
            : seatBox;
    }

    /// <summary>The box over every seat box, or null when no seat had one.</summary>
    public static Aabb? Merged(IEnumerable<Aabb> boxes) => ShelfKindRules.Merged(boxes);

    /// <summary>True when a place of the level takes the item now: the level shows, takes it, and the seat has
    /// room.</summary>
    public static bool PlaceCanPut(bool levelVisible, ShelfKind kind, StockKind? holds, StockKind stock,
        bool seatCanTake) =>
        levelVisible && ShelfPlacementRule.LevelTakes(kind, holds, stock) && seatCanTake;
}
