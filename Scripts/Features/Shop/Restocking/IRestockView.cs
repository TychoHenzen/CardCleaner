using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     What one scan of the shop found, as the restocker's plain brain reads it: the planner's sources and free
///     levels, and where each of them stands now. Ids are the planner's integers and stay the same for a node across
///     scans. A position is null, and a distance is <see cref="float.MaxValue" />, when the node is gone.
/// </summary>
public interface IRestockView
{
    IReadOnlyList<StockSource> Sources { get; }

    IReadOnlyList<FreeSlot> Slots { get; }

    /// <summary>Straight-line distance from a source to a slot; huge when either is gone.</summary>
    float Distance(int sourceId, int slotId);

    /// <summary>Where to walk to pick a source up: in front of its rack level, or to it when it is loose.</summary>
    Vector3? SourceStandPoint(int sourceId);

    /// <summary>Where to walk to shelve stock on a level: in front of it.</summary>
    Vector3? SlotStandPoint(int slotId);

    /// <summary>Where a shelf stands, which is where a box is unpacked.</summary>
    Vector3? ShelfPosition(int shelfId);
}
