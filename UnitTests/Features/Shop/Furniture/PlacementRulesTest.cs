using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Furniture;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>The decisions of the placement controller, the session and the ghost, without a node.</summary>
[TestSuite]
public class PlacementRulesTest
{
    private static readonly FurnitureFootprint Shelf = new(2f, 1f);
    private static readonly List<FurnitureRect> None = [];

    [TestCase]
    public static void AimingSnapsToTheGridAndKeepsTheTurn()
    {
        var pose = PlacementRules.AimAt(new FurniturePose(0f, 0f, 3), 8.3f, 6.2f);

        AssertThat(pose).IsEqual(new FurniturePose(8.5f, 6f, 3));
    }

    [TestCase]
    public static void RotatingWrapsAfterTheFourthQuarter()
    {
        var pose = new FurniturePose(8f, 6f, 0);
        for (var turn = 0; turn < 4; turn++)
            pose = PlacementRules.Rotated(pose);

        AssertThat(pose).IsEqual(new FurniturePose(8f, 6f, 0));
        AssertThat(PlacementRules.Rotated(new FurniturePose(8f, 6f, 3)).QuarterTurns).IsEqual(0);
    }

    [TestCase]
    public static void AMovedPieceStartsWhereItStoodAndANewBoxAtTheStartPoint()
    {
        var stood = new FurniturePose(2f, 3f, 1);

        AssertThat(PlacementRules.StartPose(stood, PlacementRules.NewBoxStart)).IsEqual(stood);
        AssertThat(PlacementRules.StartPose(null, PlacementRules.NewBoxStart)).IsEqual(new FurniturePose(8f, 6f, 0));
    }

    [TestCase]
    public static void ABlockedPoseIsNeverValidEvenOnFreeFloor()
    {
        var pose = new FurniturePose(8f, 6f, 0);

        AssertThat(PlacementRules.IsValid(false, Shelf, pose, None, FurnitureFloor.Shop)).IsTrue();
        AssertThat(PlacementRules.IsValid(true, Shelf, pose, None, FurnitureFloor.Shop)).IsFalse();
    }

    [TestCase]
    public static void APoseOffTheFloorIsNotValid()
    {
        AssertThat(PlacementRules.IsValid(false, Shelf, new FurniturePose(0f, 0f, 0), None, FurnitureFloor.Shop))
            .IsFalse();
    }

    [TestCase]
    public static void ABoxIsRefusedSilentlyWhileBusyOrWithoutAnItemAndWithAnErrorWithoutARoot()
    {
        AssertBool(PlacementRules.ForBox(true, true, true) == PlacementRefusal.Busy).IsTrue();
        AssertBool(PlacementRules.ForBox(false, false, true) == PlacementRefusal.Busy).IsTrue();
        AssertBool(PlacementRules.ForBox(false, true, false) == PlacementRefusal.Unusable).IsTrue();
        AssertBool(PlacementRules.ForBox(false, true, true) == PlacementRefusal.None).IsTrue();
    }

    [TestCase]
    public static void APieceIsRefusedWhileBusyWhenItHoldsStockOrWhenTheSceneLacksWhatItNeeds()
    {
        AssertBool(PlacementRules.ForPiece(true, true, true) == PlacementRefusal.Busy).IsTrue();
        AssertBool(PlacementRules.ForPiece(false, false, true) == PlacementRefusal.Stocked).IsTrue();
        AssertBool(PlacementRules.ForPiece(false, true, false) == PlacementRefusal.Unusable).IsTrue();
        AssertBool(PlacementRules.ForPiece(false, true, true) == PlacementRefusal.None).IsTrue();
    }

    [TestCase]
    public static void ABusyRequestWinsOverAStockedShelf()
    {
        AssertBool(PlacementRules.ForPiece(true, false, false) == PlacementRefusal.Busy).IsTrue();
    }

    [TestCase]
    public static void AKeptCommitGoesOnAndAPlacedOneEndsTheSessionAndRebakes()
    {
        AssertBool(PlacementRules.AfterCommit(CommitOutcome.Kept) == new CommitEffect(false, false, false)).IsTrue();
        AssertBool(PlacementRules.AfterCommit(CommitOutcome.Placed) == new CommitEffect(true, true, true)).IsTrue();
    }

    [TestCase]
    public static void AFreedPieceEndsTheSessionWithoutARebakeOrASuccess()
    {
        AssertBool(PlacementRules.AfterCommit(CommitOutcome.Gone) == new CommitEffect(true, false, false)).IsTrue();
    }

    [TestCase]
    public static void ThePutDownAndTheBuildNameTheirOutcomes()
    {
        AssertBool(PlacementRules.MoveOutcome(true) == CommitOutcome.Placed).IsTrue();
        AssertBool(PlacementRules.MoveOutcome(false) == CommitOutcome.Gone).IsTrue();
        AssertBool(PlacementRules.BoxOutcome(true) == CommitOutcome.Placed).IsTrue();
        AssertBool(PlacementRules.BoxOutcome(false) == CommitOutcome.Kept).IsTrue();
    }

    [TestCase]
    public static void CarryingShowsTheCarryingHintsWhateverIsAimedAt()
    {
        var hints = PlacementRules.Hints(true, false, "Shelf", true)!;

        AssertThat(hints.Select(hint => hint.Action).ToArray())
            .IsEqual(new[] { "Turn", "Cannot place here", "Cancel" });
    }

    [TestCase]
    public static void AimingAtAPieceShowsTheMoveAndPackHints()
    {
        var hints = PlacementRules.Hints(false, false, "Shelf", true)!;

        AssertThat(hints.Select(hint => hint.Key).ToArray()).IsEqual(new[] { "G", "B" });
    }

    [TestCase]
    public static void AimingAtNothingShowsNoHints()
    {
        AssertThat(PlacementRules.Hints(false, false, null, false)).IsNull();
    }

    [TestCase]
    public static void TheGhostIsGreenWhenValidAndRedOtherwiseAtTheSameAlpha()
    {
        var valid = PlacementRules.GhostTint(true);
        var invalid = PlacementRules.GhostTint(false);

        AssertThat(valid).IsEqual((0.2f, 0.9f, 0.3f, 0.45f));
        AssertThat(invalid).IsEqual((0.9f, 0.2f, 0.2f, 0.45f));
    }

    [TestCase]
    public static void TheKeysAreTurnConfirmCancelPickUpAndPack()
    {
        var table = PlacementKeyTable.All.Select(binding => (binding.Action, binding.Key, binding.Command)).ToArray();

        AssertThat(table).IsEqual(new[]
        {
            ("furniture_rotate", Key.T, PlacementCommand.Rotate),
            ("furniture_confirm", Key.E, PlacementCommand.Confirm),
            ("furniture_cancel", Key.C, PlacementCommand.Cancel),
            ("furniture_pickup", Key.G, PlacementCommand.PickUp),
            ("furniture_pack", Key.B, PlacementCommand.Pack),
        });
    }
}
