using System;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>Where a piece that no longer fits, and every box, stands on the delivery area after a load.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FurnitureSaveDeliveryTest
{
    private readonly FurnitureSaveRig _rig = new();

    [BeforeTest]
    public void Setup() => _rig.Build();

    [AfterTest]
    public void Teardown() => _rig.Dispose();

    [TestCase]
    public void APieceThatNoLongerFitsComesBackAsItsBoxAtTheDeliveryArea()
    {
        var save = FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", 0.5f, 0.5f, 0, false),
            new FurnitureRecord("shelf_unit", 8f, 6f, 0, false));

        _rig.Service.Load(save);

        var poses = _rig.PlacedPoses();
        AssertInt(poses.Count).IsEqual(1);
        AssertBool(poses[0].X == 8f && poses[0].Z == 6f).IsTrue();
        _rig.AssertBoxOnDeliveryArea("shelf_unit");
    }


    [TestCase]
    public void OverlappingRecordsKeepTheFirstAndBoxTheSecond()
    {
        _rig.Service.Load(FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", 8f, 6f, 0, false),
            new FurnitureRecord("shelf_unit", 8f, 6f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
        _rig.AssertBoxOnDeliveryArea("shelf_unit");
    }

    // The expansion's own save entry loads before the furniture's; with the order reversed the lot is not owned yet,
    // so the record on it does not fit: an error names it, and the piece comes back as its box.

    [TestCase]
    public void ARecordOnAnUnownedLotComesBackAsItsBox()
    {
        _rig.UseExpansion(new FurnitureSaveRig.FakeExpansion(owned: false));

        var errors = _rig.LoadLogged(
            FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", FurnitureSaveRig.LotX, 6f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(0);
        AssertInt(errors).IsEqual(1);
        _rig.AssertBoxOnDeliveryArea("shelf_unit");
    }


    [TestCase]
    public void ARestoredBoxCountsAsAnOccupantOfTheDeliveryArea()
    {
        // Slot 0 of the delivery grid is centred on this offset from the marker, which stands at the origin.
        var slotZero = DefaultDeliveryGrid.SlotOffset(0);
        var save = FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", slotZero.X, slotZero.Z, 0, true));
        _rig.Service.Load(save);
        var incoming = GD.Load<PackedScene>(FurnitureSaveRig.BoxScenePath).Instantiate<Node3D>();

        var placement = _rig.Delivery.FindPlacement(
            DefaultDeliveryGrid.Columns,
            DefaultDeliveryGrid.Rows,
            new Vector2(DefaultDeliveryGrid.CellWidth, DefaultDeliveryGrid.CellDepth),
            incoming);
        incoming.Free();

        AssertBool(placement.HasValue).IsTrue();
        AssertBool(placement!.Value.Slot == 0 && placement.Value.Lift == 0f).IsFalse();
    }

    // A save writes the placed pieces first, so a piece that no longer fits is read before every saved box.

    [TestCase]
    public void AMisfitPiecesBoxLeavesTheFirstCellToABoxSavedAfterIt()
    {
        var first = DefaultDeliveryGrid.SlotOffset(0);
        var save = FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", 0.5f, 0.5f, 0, false),
            new FurnitureRecord("shelf_unit", first.X, first.Z, 0, true));

        _rig.Service.Load(save);

        var boxes = _rig.BoxRoot.GetChildren().OfType<FurnitureBox>().ToList();
        AssertInt(boxes.Count).IsEqual(2);
        var onTheFirstCell = boxes.Count(box =>
            Mathf.Abs(box.GlobalPosition.X - first.X) < 0.01f && Mathf.Abs(box.GlobalPosition.Z - first.Z) < 0.01f);
        AssertInt(onTheFirstCell).IsEqual(1);
    }

    // The area stands on the shop floor here, so a piece restored by a later record can stand on its first cell.

    [TestCase]
    public void AMisfitPiecesBoxStaysClearOfAPieceRestoredAfterIt()
    {
        _rig.Delivery.Position = new Vector3(8f, 0f, 6f);
        var first = _rig.Delivery.Position + DefaultDeliveryGrid.SlotOffset(0);
        var save = FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", 0.5f, 0.5f, 0, false),
            new FurnitureRecord("shelf_unit", first.X, first.Z, 0, false));

        _rig.Service.Load(save);

        _rig.AssertTheBoxStaysClearOfThePiece();
    }

    // A kept piece is moved by the load, so the physics space still has it where it stood before.

    [TestCase]
    public async Task AMisfitPiecesBoxStaysClearOfAStandingPieceTheLoadMoves()
    {
        _rig.Delivery.Position = new Vector3(8f, 0f, 6f);
        var first = _rig.Delivery.Position + DefaultDeliveryGrid.SlotOffset(0);
        _rig.Place(18f, 9f, 0, "StarterShelf");
        AssertThat(await BoundedWait.PhysicsFrames(2)).IsNull();
        var save = FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", first.X, first.Z, 0, false, "StarterShelf"),
            new FurnitureRecord("shelf_unit", 0.5f, 0.5f, 0, false));

        _rig.Service.Load(save);

        _rig.AssertTheBoxStaysClearOfThePiece();
    }
}
