using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Furniture;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>The decisions of a furniture box, the lookups of the catalogs and the names of placed pieces.</summary>
[TestSuite]
public class FurnitureBoxRulesTest
{
    public sealed record Row(string Id);

    [TestCase]
    public static void ABoxOpensOnlyWhenItHasASceneAndPlacementIsIdle()
    {
        AssertThat(FurnitureBoxRules.CanInteract(true, false)).IsTrue();
        AssertThat(FurnitureBoxRules.CanInteract(true, true)).IsFalse();
        AssertThat(FurnitureBoxRules.CanInteract(false, false)).IsFalse();
    }

    [TestCase]
    public static void ABoxWithNoPlacementServiceCannotBeOpened()
    {
        AssertThat(FurnitureBoxRules.CanInteract(true, null)).IsFalse();
    }

    [TestCase]
    public static void ThePromptNamesTheItemOrFallsBackToFurniture()
    {
        AssertThat(FurnitureBoxRules.Prompt("Shelf unit")).IsEqual("Unbox and place Shelf unit");
        AssertThat(FurnitureBoxRules.Prompt(null)).IsEqual("Unbox and place furniture");
    }

    [TestCase]
    public static void ABoxOnTheFloorStandsAtTheFixedHeight()
    {
        AssertThat(FurnitureBoxRules.OnFloor(3f, 4f)).IsEqual(new Vector3(3f, FurnitureBoxRules.BoxHeight, 4f));
    }

    [TestCase]
    public static void ABoxInADeliveryCellSitsAtTheCellOffsetLiftedByItsStack()
    {
        var spot = FurnitureBoxRules.InCell(new Vector3(8f, 0f, 6f), new Vector3(1f, 0.5f, -1f), 0.25f);

        AssertThat(spot).IsEqual(new Vector3(9f, 0.75f, 5f));
    }

    [TestCase]
    public static void TheLookupFindsTheFirstExactIdAndIgnoresCase()
    {
        var rows = new List<Row> { new("shelf_unit"), new("storage_rack"), new("shelf_unit") };

        AssertThat(FurnitureLookup.Find(rows, row => row.Id, "storage_rack")).IsSame(rows[1]);
        AssertThat(FurnitureLookup.Find(rows, row => row.Id, "shelf_unit")).IsSame(rows[0]);
        AssertThat(FurnitureLookup.Find(rows, row => row.Id, "Shelf_Unit")).IsNull();
        AssertThat(FurnitureLookup.Find(new List<Row>(), row => row.Id, "shelf_unit")).IsNull();
    }

    [TestCase]
    public static void ASavedNameIsKeptWhenItIsValidAndFree()
    {
        AssertThat(FurnitureNames.Choose("StarterShelf", true, _ => false)).IsEqual("StarterShelf");
    }

    [TestCase]
    public static void ATakenOrInvalidOrEmptySavedNameGetsTheFirstFreeGeneratedName()
    {
        var taken = new HashSet<string> { "StarterShelf", "Furniture0", "Furniture1" };

        AssertThat(FurnitureNames.Choose("StarterShelf", true, taken.Contains)).IsEqual("Furniture2");
        AssertThat(FurnitureNames.Choose("Bad/Name", false, taken.Contains)).IsEqual("Furniture2");
        AssertThat(FurnitureNames.Choose("", true, taken.Contains)).IsEqual("Furniture2");
        AssertThat(FurnitureNames.Choose(null, false, taken.Contains)).IsEqual("Furniture2");
    }

    [TestCase]
    public static void TheFirstFreeGeneratedNameStartsAtZero()
    {
        AssertThat(FurnitureNames.Free(_ => false)).IsEqual("Furniture0");
    }
}
