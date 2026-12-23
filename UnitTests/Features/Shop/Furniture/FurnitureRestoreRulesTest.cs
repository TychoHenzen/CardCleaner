using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Furniture;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>The decisions of loading the saved furniture: what a record comes to on a given floor.</summary>
[TestSuite]
public class FurnitureRestoreRulesTest
{
    private const float LotMinX = -8f;
    private const float LotX = -4f;
    private static readonly FurnitureFootprint Shelf = new(2f, 1f);
    private static readonly List<FurnitureRect> None = [];

    private static FurnitureRecord Piece(float x, float z, string id = "shelf_unit", string? name = null) =>
        new(id, x, z, 0, false, name);

    private static FurnitureFloorArea FloorWithLot(bool owned)
    {
        var lot = new ExpansionLot("lot_test", 1, 100, "lot_test", 10, 1, "Test lot", LotMinX);
        var plan = new ExpansionPlan([lot], owned ? new HashSet<string> { lot.Id } : new HashSet<string>());
        return FurnitureFloor.For(plan);
    }

    [TestCase]
    public static void ARecordOnTheShopFloorFits()
    {
        AssertThat(FurnitureRestoreRules.Judge(Piece(8f, 6f), Shelf, None, FurnitureFloor.Shop))
            .IsEqual(RestoreVerdict.Fits);
    }

    [TestCase]
    public static void AnIdTheCatalogLacksIsUnknown()
    {
        AssertThat(FurnitureRestoreRules.Judge(Piece(8f, 6f, "nope"), null, None, FurnitureFloor.Shop))
            .IsEqual(RestoreVerdict.UnknownItem);
    }

    [TestCase]
    public static void APieceAgainstAWallNoLongerFits()
    {
        AssertThat(FurnitureRestoreRules.Judge(Piece(0.5f, 0.5f), Shelf, None, FurnitureFloor.Shop))
            .IsEqual(RestoreVerdict.NoFit);
    }

    [TestCase]
    public static void AnOverlapWithAnEarlierPieceDoesNotFit()
    {
        var earlier = new List<FurnitureRect> { FurniturePlacementModel.RectOf(Shelf, new FurniturePose(8f, 6f, 0)) };

        AssertThat(FurnitureRestoreRules.Judge(Piece(8f, 6f), Shelf, earlier, FurnitureFloor.Shop))
            .IsEqual(RestoreVerdict.NoFit);
    }

    [TestCase]
    public static void ARecordOnAnOwnedLotFits()
    {
        AssertThat(FurnitureRestoreRules.Judge(Piece(LotX, 6f), Shelf, None, FloorWithLot(owned: true)))
            .IsEqual(RestoreVerdict.Fits);
    }

    // The expansion's own save entry must load before the furniture's; with the order reversed the lot is not owned
    // yet, so the record on it does not fit and the piece comes back as its box.
    [TestCase]
    public static void ARecordOnAnUnownedLotDoesNotFit()
    {
        AssertThat(FurnitureRestoreRules.Judge(Piece(LotX, 6f), Shelf, None, FloorWithLot(owned: false)))
            .IsEqual(RestoreVerdict.NoFit);
    }

    [TestCase]
    public static void ARecordWithANonFinitePositionIsNotPlaceable()
    {
        AssertThat(FurnitureRestoreRules.HasFinitePosition(Piece(float.NaN, 6f))).IsFalse();
        AssertThat(FurnitureRestoreRules.HasFinitePosition(Piece(8f, float.PositiveInfinity))).IsFalse();
        AssertThat(FurnitureRestoreRules.HasFinitePosition(Piece(8f, 6f))).IsTrue();
    }

    [TestCase]
    public static void OnlyARecordWithANameClaimsAStandingPiece()
    {
        AssertThat(FurnitureRestoreRules.NamesAPiece(Piece(8f, 6f, name: "Furniture0"))).IsTrue();
        AssertThat(FurnitureRestoreRules.NamesAPiece(Piece(8f, 6f, name: ""))).IsFalse();
        AssertThat(FurnitureRestoreRules.NamesAPiece(Piece(8f, 6f))).IsFalse();
    }

    [TestCase]
    public static void AStandingPieceOfAnotherKindIsNotTheSavedPiece()
    {
        AssertThat(FurnitureRestoreRules.IsSavedPiece(Piece(8f, 6f), "shelf_unit")).IsTrue();
        AssertThat(FurnitureRestoreRules.IsSavedPiece(Piece(8f, 6f), "storage_rack")).IsFalse();
        AssertThat(FurnitureRestoreRules.IsSavedPiece(Piece(8f, 6f), null)).IsFalse();
    }

    [TestCase]
    public static void ThePieceRecordCarriesItsPoseAndNameAndTheBoxRecordItsSpot()
    {
        AssertThat(FurnitureRecord.ForPiece("shelf_unit", new FurniturePose(4f, 3f, 1), "Furniture2"))
            .IsEqual(new FurnitureRecord("shelf_unit", 4f, 3f, 1, false, "Furniture2"));
        AssertThat(FurnitureRecord.ForBox("shelf_unit", 6f, 2f))
            .IsEqual(new FurnitureRecord("shelf_unit", 6f, 2f, 0, true));
    }
}
