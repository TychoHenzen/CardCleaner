using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>What a record of a placed piece comes to when it is restored.</summary>
public enum RestoreVerdict
{
    /// <summary>The catalog has no item of that id; the record is skipped.</summary>
    UnknownItem,

    /// <summary>The pose is not valid on the floor; the piece comes back packed in its box.</summary>
    NoFit,

    /// <summary>The piece stands at the saved pose.</summary>
    Fits
}

/// <summary>The decisions of loading the saved furniture, without a node.</summary>
public static class FurnitureRestoreRules
{
    /// <summary>A record whose position is not a finite number cannot be placed anywhere.</summary>
    public static bool HasFinitePosition(FurnitureRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return float.IsFinite(record.X) && float.IsFinite(record.Z);
    }

    /// <summary>Whether a record names the standing piece it should keep; a box or an old save does not.</summary>
    public static bool NamesAPiece(FurnitureRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return record.Name is { Length: > 0 };
    }

    /// <summary>
    ///     Whether the piece standing under the record's name is the saved piece. A piece of another kind under the
    ///     name is not, and the record makes its own.
    /// </summary>
    public static bool IsSavedPiece(FurnitureRecord record, string? standingItemId)
    {
        ArgumentNullException.ThrowIfNull(record);
        return standingItemId == record.Id;
    }

    /// <summary>
    ///     Judges a record of a placed piece against the catalog, the pieces restored before it and the floor. A
    ///     <c>null</c> footprint stands for an id the catalog does not have.
    /// </summary>
    public static RestoreVerdict Judge(
        FurnitureRecord record,
        FurnitureFootprint? footprint,
        IReadOnlyList<FurnitureRect> placed,
        FurnitureFloorArea floor)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (footprint is not { } known)
            return RestoreVerdict.UnknownItem;
        var pose = new FurniturePose(record.X, record.Z, record.QuarterTurns);
        return FurniturePlacementModel.IsValid(known, pose, placed, floor) ? RestoreVerdict.Fits : RestoreVerdict.NoFit;
    }
}
