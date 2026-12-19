using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using Saveable;
using CardCleaner.Scripts.Features.Shop.Expansion;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     The load half of <see cref="FurnitureSaveService" />: makes the furniture match the records. A load keeps each
///     standing piece whose record has its name and item and puts it at the saved pose, so its price tags and stock
///     load onto the same nodes, and frees every piece no record keeps. Boxes are always replaced.
/// </summary>
public partial class FurnitureSaveService
{
    public void Load(NodeSave save)
    {
        if (!save.TryGetProperty<string>(RecordsKey, out var json))
            return;

        if (Furniture == null || Boxes == null || FurnitureRoot == null || BoxRoot == null)
        {
            ILog.Error("FurnitureSaveService is missing an export; furniture was not restored");
            return;
        }

        var records = FurnitureSaveCodec.Decode(json);
        ClearBoxes();

        var standing = StandingByName();
        var placedRects = new List<FurnitureRect>();
        var misfits = new List<FurnitureRecord>();
        var floor = CurrentFloor();
        foreach (var record in records)
        {
            if (!FurnitureRestoreRules.HasFinitePosition(record))
            {
                ILog.Error($"Furniture record '{record.Id}' has a non-finite position; skipped");
                continue;
            }

            if (record.IsBox)
                RestoreBox(record);
            else if (!RestorePlaced(record, TakeStanding(standing, record), placedRects, floor))
                misfits.Add(record);
        }

        foreach (var unclaimed in standing.Values)
            Discard(unclaimed);
        // Last, so the search of the delivery area sees every restored box and piece, and none that is gone.
        foreach (var record in misfits)
            BoxSpawn.OnDeliveryArea(record.Id, new Vector2(record.X, record.Z));
        Navigation?.Rebake();
    }

    private void ClearBoxes()
    {
        foreach (var box in FurnitureBoxes().ToList())
        {
            box.GetParent()?.RemoveChild(box);
            box.Free();
        }
    }

    private Dictionary<string, PlacedFurniture> StandingByName() =>
        FurnitureRoot!.GetChildren().OfType<PlacedFurniture>().ToDictionary(placed => placed.Name.ToString());

    /// <summary>
    ///     The standing piece a placed record keeps: same name and same item. It leaves the pool either way.
    /// </summary>
    private static PlacedFurniture? TakeStanding(Dictionary<string, PlacedFurniture> standing, FurnitureRecord record)
    {
        if (!FurnitureRestoreRules.NamesAPiece(record) || !standing.Remove(record.Name!, out var piece))
            return null;
        if (FurnitureRestoreRules.IsSavedPiece(record, piece.Item?.Id))
            return piece;

        // A piece of another kind under the saved name is not the saved piece; the record makes its own.
        Discard(piece);
        return null;
    }

    private static void Discard(PlacedFurniture piece)
    {
        piece.GetParent()?.RemoveChild(piece);
        piece.Free();
    }

    /// <summary>
    ///     The floor the records are judged on. The owned lots come from <see cref="IShopExpansion" />, which is
    ///     restored by its own save entry first: both services load first, and the expansion node sits before this
    ///     one in the Services provider. With the order reversed the lots are not owned yet and a record standing on
    ///     one comes back as its box with an error
    ///     (<c>FurnitureRestoreRulesTest.ARecordOnAnUnownedLotDoesNotFit</c>).
    /// </summary>
    private FurnitureFloorArea CurrentFloor()
    {
        if (_services is { } services && services.Has<IShopExpansion>())
            return ExpansionFloor.For(services.Get<IShopExpansion>());

        ILog.Error("FurnitureSaveService has no IShopExpansion; furniture is restored on the base shop floor");
        return FurnitureFloor.Shop;
    }

    /// <summary>
    ///     Puts the record's piece on the floor: <paramref name="kept" /> moved to the saved pose when the scene
    ///     already has it, else a new piece. A record that is not in the catalog is skipped with an error. False for
    ///     one that no longer fits: it gets no piece, and the caller owes the player its box. The kept piece goes
    ///     in both cases.
    /// </summary>
    private bool RestorePlaced(
        FurnitureRecord record, PlacedFurniture? kept, List<FurnitureRect> placedRects, FurnitureFloorArea floor)
    {
        var item = Furniture!.Find(record.Id);
        var verdict = FurnitureRestoreRules.Judge(record, item?.Footprint, placedRects, floor);
        if (verdict == RestoreVerdict.UnknownItem)
        {
            ILog.Error($"Furniture record '{record.Id}' is not in the furniture catalog; skipped");
            DiscardIfAny(kept);
            return true;
        }

        if (verdict == RestoreVerdict.NoFit)
        {
            // The player keeps the piece: it was valid when saved, so an item that grew since, or a lot that is not
            // owned (yet), must not delete it. It comes back packed on the delivery area, to be placed again.
            ILog.Error($"Furniture record '{record.Id}' no longer fits the shop floor; it is back in its box");
            DiscardIfAny(kept);
            return false;
        }

        var pose = new FurniturePose(record.X, record.Z, record.QuarterTurns);
        if (kept != null)
        {
            kept.SetCarried(false);
            kept.Place(pose);
            CountAsRestored(kept, placedRects);
            return true;
        }

        var placed = PlacedFurniture.Create(item!, pose);
        if (placed == null)
        {
            ILog.Error($"Furniture record '{record.Id}' could not be instanced; skipped");
            return true;
        }

        placed.StandUnder(FurnitureRoot!, record.Name);
        CountAsRestored(placed, placedRects);
        return true;
    }

    // Takes up its floor for the later records, and counts on the delivery area at once: a moved piece is still at
    // its old spot in the physics space until the load has returned.
    private void CountAsRestored(PlacedFurniture piece, List<FurnitureRect> placedRects)
    {
        placedRects.Add(piece.Rect);
        DeliveryPoint?.Track(piece);
    }

    private static void DiscardIfAny(PlacedFurniture? piece)
    {
        if (piece != null)
            Discard(piece);
    }

    // A box that cannot be made is logged by the spawn and skipped.
    private void RestoreBox(FurnitureRecord record) =>
        BoxSpawn.At(record.Id, new Vector2(record.X, record.Z));

    private FurnitureBoxSpawn BoxSpawn => new(Boxes!, BoxRoot!, DeliveryPoint);
}
