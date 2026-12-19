using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>The decisions of furniture placement that need no node.</summary>
internal static class PlacementRules
{
    /// <summary>The floor point a new box starts at, before the first aim.</summary>
    public static readonly FurniturePose NewBoxStart = new(8f, 6f, 0);

    /// <summary>The ghost's colour: green while the pose is valid, red otherwise.</summary>
    public static GhostTint GhostTintOf(bool valid) =>
        valid ? new GhostTint(0.2f, 0.9f, 0.3f, 0.45f) : new GhostTint(0.9f, 0.2f, 0.2f, 0.45f);

    /// <summary>The pose after the aim moves to a floor point: snapped to the grid, the turn kept.</summary>
    public static FurniturePose AimAt(FurniturePose pose, float x, float z) =>
        new(FurniturePlacementModel.Snap(x), FurniturePlacementModel.Snap(z), pose.QuarterTurns);

    /// <summary>The pose after one quarter turn.</summary>
    public static FurniturePose Rotated(FurniturePose pose) =>
        pose with { QuarterTurns = FurniturePlacementModel.Turn(pose.QuarterTurns, 1) };

    /// <summary>The pose a session starts at: where a moved piece stood, or the start of a new box.</summary>
    public static FurniturePose StartPose(FurniturePose? oldPose, FurniturePose newPiecePose) =>
        oldPose ?? newPiecePose;

    /// <summary>Whether the carried piece may be put down: nothing blocks it and it fits the floor.</summary>
    public static bool IsValid(
        bool blocked,
        FurnitureFootprint footprint,
        FurniturePose pose,
        IReadOnlyList<FurnitureRect> placed,
        FurnitureFloorArea floor) =>
        !blocked && FurniturePlacementModel.IsValid(footprint, pose, placed, floor);

    /// <summary>Whether a box may be unboxed into placement.</summary>
    public static PlacementRefusal ForBox(bool active, bool hasItem, bool hasRoot)
    {
        if (active || !hasItem)
            return PlacementRefusal.Busy;
        return hasRoot ? PlacementRefusal.None : PlacementRefusal.Unusable;
    }

    /// <summary>Whether a placed piece may be moved or packed.</summary>
    public static PlacementRefusal ForPiece(bool active, bool canPickUp, bool usable)
    {
        if (active)
            return PlacementRefusal.Busy;
        if (!canPickUp)
            return PlacementRefusal.Stocked;
        return usable ? PlacementRefusal.None : PlacementRefusal.Unusable;
    }

    /// <summary>What a confirm does with the outcome of the commit.</summary>
    public static CommitEffect AfterCommit(CommitOutcome outcome) => outcome switch
    {
        CommitOutcome.Kept => new CommitEffect(false, false, false),
        CommitOutcome.Placed => new CommitEffect(true, true, true),
        _ => new CommitEffect(true, false, false),
    };

    /// <summary>The outcome of putting a carried placed piece down: gone when a load freed it.</summary>
    public static CommitOutcome MoveOutcome(bool putDown) => putDown ? CommitOutcome.Placed : CommitOutcome.Gone;

    /// <summary>The outcome of standing up a new piece from a box: kept when it could not be made.</summary>
    public static CommitOutcome BoxOutcome(bool built) => built ? CommitOutcome.Placed : CommitOutcome.Kept;

    /// <summary>The key hints to show, or null when there is none.</summary>
    public static IReadOnlyList<ControlHint>? Hints(
        bool active, bool valid, string? aimedName, bool aimedCanPickUp)
    {
        if (active)
            return PlacementHints.Carrying(valid);
        return aimedName == null ? null : PlacementHints.Aimed(aimedName, aimedCanPickUp);
    }
}
