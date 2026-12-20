using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Shelves;

[TestSuite]
public class ShelfTargetRulesTest
{
    [TestCase]
    public void ALevelTargetAndAPlaceTargetHaveTheirOwnNames()
    {
        AssertThat(ShelfTargetRules.TargetName("Level1", null)).IsEqual("Level1Target");
        AssertThat(ShelfTargetRules.TargetName("Level1", "Seat2")).IsEqual("Level1Seat2Target");
        AssertThat(ShelfTargetRules.NoTriggerMessage("Level1Target")).Contains("Level1Target");
    }

    [TestCase]
    public void APlaceTargetFollowsItsSeatAndALevelTargetItsLevel()
    {
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(true, true, false, 0, false)).IsTrue();
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(true, false, true, 5, true)).IsTrue();
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(true, false, false, 5, true)).IsFalse();
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(false, false, false, 1, false)).IsTrue();
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(false, false, false, 0, true)).IsTrue();
        AssertThat(ShelfTargetRules.HoldsOrHasRoom(false, true, true, 0, false)).IsFalse();
    }

    [TestCase]
    public void TheTargetIsOnTheInteractionLayerOnlyWhileItIsOpen()
    {
        AssertThat(ShelfTargetRules.LayerFor(true, true, true)).IsEqual(ShelfTargetRules.InteractableLayerBit);
        AssertThat(ShelfTargetRules.LayerFor(false, true, true)).IsEqual(0u);
        AssertThat(ShelfTargetRules.LayerFor(true, false, true)).IsEqual(0u);
        AssertThat(ShelfTargetRules.LayerFor(true, true, false)).IsEqual(0u);
    }

    [TestCase]
    public void ASeatBoxIsTheTriggerBoxGrownDownToTheSurface()
    {
        var box = ShelfTargetRules.SeatBox(Transform3D.Identity, Transform3D.Identity, new Vector3(2f, 0.2f, 1f),
            new Vector3(0f, -1f, 0f));

        AssertThat(box.Position.X).IsEqual(-1f);
        AssertThat(box.End.X).IsEqual(1f);
        AssertFloat(box.End.Y).IsEqualApprox(0.1f, 0.001f);
        AssertThat(box.Position.Y).IsEqual(-1f - ShelfTargetRules.SurfaceMargin);
    }

    [TestCase]
    public void ASeatBoxAboveTheSurfaceIsNotGrown()
    {
        var box = ShelfTargetRules.SeatBox(Transform3D.Identity, Transform3D.Identity, new Vector3(2f, 0.2f, 1f),
            new Vector3(0f, 5f, 0f));

        AssertThat(box.Position.Y).IsEqual(-0.1f);
    }

    [TestCase]
    public void SeatBoxesMergeIntoOneAndNoBoxesIntoNone()
    {
        var merged = ShelfTargetRules.Merged([new Aabb(Vector3.Zero, Vector3.One), new Aabb(new Vector3(2f, 0f, 0f),
            Vector3.One)]);

        AssertThat(merged).IsNotNull();
        AssertThat(merged!.Value.Size).IsEqual(new Vector3(3f, 1f, 1f));
        AssertThat(ShelfTargetRules.Merged([])).IsNull();
    }

    [TestCase]
    public void APlaceTakesAnItemOnlyWhenItsLevelShowsAndTakesItAndTheSeatHasRoom()
    {
        AssertThat(ShelfTargetRules.PlaceCanPut(true, ShelfKind.CardShelf, null, StockKind.Card, true)).IsTrue();
        AssertThat(ShelfTargetRules.PlaceCanPut(false, ShelfKind.CardShelf, null, StockKind.Card, true)).IsFalse();
        AssertThat(ShelfTargetRules.PlaceCanPut(true, ShelfKind.CardShelf, null, StockKind.Booster, true)).IsFalse();
        AssertThat(ShelfTargetRules.PlaceCanPut(true, ShelfKind.CardShelf, null, StockKind.Card, false)).IsFalse();
    }
}
