using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>What a shelf's kind decides: its group, its editor default and the box that stands for its
/// colliders.</summary>
public static class ShelfKindRules
{
    /// <summary>Scene-tree group of every product shelf and card shelf, for shop code that lists sales stock.</summary>
    public const string SalesGroupName = "sales_shelves";

    /// <summary>Scene-tree group of every storage rack.</summary>
    public const string StorageGroupName = "storage_racks";

    /// <summary>The kind of a shelf that sets none.</summary>
    public const ShelfKind DefaultKind = ShelfKind.CardShelf;

    /// <summary>The name of the shelf's kind property, which the editor can revert.</summary>
    public const string KindProperty = "Kind";

    /// <summary>The name of the trigger box over a shelf's bounds.</summary>
    public const string FootprintVolumeName = "ShelfFootprint";

    /// <summary>True for a storage rack.</summary>
    public static bool IsStorage(ShelfKind kind) => kind == ShelfKind.StorageRack;

    /// <summary>The group a shelf of this kind joins.</summary>
    public static string GroupFor(ShelfKind kind) => IsStorage(kind) ? StorageGroupName : SalesGroupName;

    /// <summary>True when the editor offers a revert for the property.</summary>
    public static bool RevertsProperty(string property) => property == KindProperty;

    /// <summary>True when the shelf still needs its footprint box: it has colliders and no box yet.</summary>
    public static bool NeedsFootprint(int shapeCount, bool hasVolume) => shapeCount > 0 && !hasVolume;

    /// <summary>The box over all the given boxes, or null when there are none.</summary>
    public static Aabb? Merged(IEnumerable<Aabb> boxes)
    {
        var list = boxes.ToList();
        return list.Count == 0 ? null : list.Skip(1).Aggregate(list[0], (box, next) => box.Merge(next));
    }
}
