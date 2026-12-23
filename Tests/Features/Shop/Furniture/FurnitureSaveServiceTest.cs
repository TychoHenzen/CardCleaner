using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Furniture;
using Godot;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>
///     Save and load of the shop's placed shelves and unopened boxes, without the shop scene. What a record comes to
///     is tested in the unit tier (FurnitureRestoreRulesTest).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FurnitureSaveServiceTest
{
    private readonly FurnitureSaveRig _rig = new();

    [BeforeTest]
    public void Setup() => _rig.Build();

    [AfterTest]
    public void Teardown() => _rig.Dispose();

    [TestCase]
    public void TwoShelvesRoundTripWithIdenticalPoses()
    {
        _rig.Place(8f, 6f, 0);
        _rig.Place(4f, 3f, 1);
        var save = new NodeSave();
        _rig.Service.Save(save);
        _rig.ClearPlaced();

        _rig.Service.Load(save);

        var poses = _rig.PlacedPoses();
        AssertInt(poses.Count).IsEqual(2);
        AssertBool(poses.Any(p => p.X == 8f && p.Z == 6f && p.QuarterTurns == 0)).IsTrue();
        AssertBool(poses.Any(p => p.X == 4f && p.Z == 3f && p.QuarterTurns == 1)).IsTrue();
    }


    [TestCase]
    public void AnUnknownIdIsSkippedAndTheRestLoad()
    {
        var errors = _rig.LoadLogged(FurnitureSaveRig.SaveWith(
            new FurnitureRecord("nope", 8f, 6f, 0, false),
            new FurnitureRecord("shelf_unit", 4f, 3f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
        AssertInt(errors).IsEqual(1);
    }


    [TestCase]
    public void NonFiniteCoordinatesAreSkipped()
    {
        var errors = _rig.LoadLogged(FurnitureSaveRig.SaveWith(
            new FurnitureRecord("shelf_unit", float.NaN, 6f, 0, false),
            new FurnitureRecord("shelf_unit", 8f, 6f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
        AssertInt(errors).IsEqual(1);
    }


    [TestCase]
    public void ARecordOnAnOwnedLotLoads()
    {
        _rig.UseExpansion(new FurnitureSaveRig.FakeExpansion(owned: true));

        var errors = _rig.LoadLogged(
            FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", FurnitureSaveRig.LotX, 6f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
        AssertInt(errors).IsEqual(0);
    }


    [TestCase]
    public void AMissingExpansionServiceIsLoggedAndTheBaseFloorUsed()
    {
        _rig.UseExpansion(null);

        var errors = _rig.LoadLogged(
            FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", 8f, 6f, 0, false)));

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
        AssertInt(errors).IsEqual(1);
    }


    [TestCase]
    public void AnUnopenedBoxReturns()
    {
        var box = GD.Load<PackedScene>(FurnitureSaveRig.BoxScenePath).Instantiate<FurnitureBox>();
        _rig.BoxRoot.AddChild(box);
        box.GlobalPosition = new Vector3(6f, 0.5f, 2f);
        var save = new NodeSave();
        _rig.Service.Save(save);
        _rig.BoxRoot.RemoveChild(box);
        box.Free();

        _rig.Service.Load(save);

        var boxes = _rig.BoxRoot.GetChildren().OfType<FurnitureBox>().ToList();
        AssertInt(boxes.Count).IsEqual(1);
        AssertString(boxes[0].Item!.Id).IsEqual("shelf_unit");
        AssertBool(Mathf.Abs(boxes[0].GlobalPosition.X - 6f) < 0.01f).IsTrue();
        AssertBool(Mathf.Abs(boxes[0].GlobalPosition.Z - 2f) < 0.01f).IsTrue();
    }


    [TestCase]
    public void LoadReplacesInsteadOfAdding()
    {
        _rig.Place(8f, 6f, 0);
        var save = new NodeSave();
        _rig.Service.Save(save);

        _rig.Service.Load(save);
        _rig.Service.Load(save);

        AssertInt(_rig.PlacedPoses().Count).IsEqual(1);
    }


    [TestCase]
    public void ASaveWithoutTheKeyLoadsNothing()
    {
        _rig.Service.Load(new NodeSave());

        AssertInt(_rig.PlacedPoses().Count).IsEqual(0);
        AssertInt(_rig.BoxRoot.GetChildren().OfType<FurnitureBox>().Count()).IsEqual(0);
    }


    [TestCase]
    public void ASaveWithoutTheKeyLeavesTheStandingPieceAndBox()
    {
        var starter = _rig.Place(8f, 6f, 0, "StarterShelf");
        var box = GD.Load<PackedScene>(FurnitureSaveRig.BoxScenePath).Instantiate<FurnitureBox>();
        _rig.BoxRoot.AddChild(box);

        _rig.Service.Load(new NodeSave());

        AssertBool(GodotObject.IsInstanceValid(starter) && starter.GetParent() == _rig.FurnitureRoot).IsTrue();
        AssertBool(starter.Pose == new FurniturePose(8f, 6f, 0)).IsTrue();
        AssertBool(GodotObject.IsInstanceValid(box) && box.GetParent() == _rig.BoxRoot).IsTrue();
    }


    [TestCase]
    public void AnUnreadableListThrowsBeforeAnyPieceOrBoxIsTouched()
    {
        var starter = _rig.Place(8f, 6f, 0, "StarterShelf");
        var box = GD.Load<PackedScene>(FurnitureSaveRig.BoxScenePath).Instantiate<FurnitureBox>();
        _rig.BoxRoot.AddChild(box);
        var save = new NodeSave();
        save.SetOrAddProperty(FurnitureSaveService.RecordsKey, "not a list");

        AssertThrown(() => _rig.Service.Load(save)).IsInstanceOf<FormatException>();

        AssertBool(GodotObject.IsInstanceValid(starter) && starter.GetParent() == _rig.FurnitureRoot).IsTrue();
        AssertBool(GodotObject.IsInstanceValid(box) && box.GetParent() == _rig.BoxRoot).IsTrue();
    }


    [TestCase]
    public void EveryPieceKeepsItsNameThroughASaveAndLoad()
    {
        var first = _rig.Place(4f, 3f, 0);
        _rig.Place(8f, 3f, 0);
        _rig.FurnitureRoot.RemoveChild(first);
        first.Free();
        _rig.Place(12f, 3f, 0);
        _rig.Place(8f, 8f, 0, "StarterShelf");
        var names = _rig.PlacedNames();
        var save = new NodeSave();
        _rig.Service.Save(save);
        _rig.ClearPlaced();

        _rig.Service.Load(save);

        AssertThat(string.Join(",", names)).IsEqual("Furniture1,Furniture0,StarterShelf");
        AssertThat(string.Join(",", _rig.PlacedNames())).IsEqual(string.Join(",", names));
    }


    [TestCase]
    public void ALoadKeepsTheStandingPieceItsRecordNamesAndMovesIt()
    {
        var starter = _rig.Place(8f, 6f, 0, "StarterShelf");
        var save = FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", 4f, 3f, 1, false, "StarterShelf"));

        _rig.Service.Load(save);

        // The same node, so its price tags and stock load onto it, at the saved pose.
        AssertBool(GodotObject.IsInstanceValid(starter)).IsTrue();
        AssertThat(string.Join(",", _rig.PlacedNames())).IsEqual("StarterShelf");
        AssertBool(starter.Pose == new FurniturePose(4f, 3f, 1)).IsTrue();
    }


    [TestCase]
    public void ALoadFreesAStandingPieceThatNoRecordKeeps()
    {
        _rig.Place(8f, 6f, 0, "StarterShelf");
        var save = FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", 4f, 3f, 0, true));

        _rig.Service.Load(save);

        // A packed starting shelf stays packed: its box comes back and the shelf does not.
        AssertInt(_rig.PlacedNames().Count).IsEqual(0);
        AssertInt(_rig.BoxRoot.GetChildren().OfType<FurnitureBox>().Count()).IsEqual(1);
    }


    [TestCase]
    public void APieceOfAnotherKindUnderTheSavedNameIsReplaced()
    {
        var item = GD.Load<FurnitureCatalog>(FurnitureSaveRig.CatalogPath).Find("product_shelf")!;
        var other = PlacedFurniture.Create(item, new FurniturePose(8f, 6f, 0))!;
        other.StandUnder(_rig.FurnitureRoot, "StarterShelf");
        var save = FurnitureSaveRig.SaveWith(new FurnitureRecord("shelf_unit", 8f, 6f, 0, false, "StarterShelf"));

        _rig.Service.Load(save);

        var restored = _rig.FurnitureRoot.GetChildren().OfType<PlacedFurniture>().Single();
        AssertThat(restored.Name.ToString()).IsEqual("StarterShelf");
        AssertThat(restored.Item!.Id).IsEqual("shelf_unit");
    }
}
