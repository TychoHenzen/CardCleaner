using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Scripts.Features.Shop.Ordering;
using Godot;
using static CardCleaner.Tests.Features.Shop.Ordering.DeliveryAreas;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class DeliveryPlacerTest
{
    private static readonly DeliveryOccupant[] NoOccupants = [];

    [TestCase]
    public static void TheGridIsCentredOnTheMarkerAndFilledRowByRow()
    {
        var cell = new Vector2(2f, 1f);

        AssertThat(DeliveryPlacer.GridOffset(0, 3, 2, cell)).IsEqual(new Vector3(-2f, 0f, -0.5f));
        AssertThat(DeliveryPlacer.GridOffset(2, 3, 2, cell)).IsEqual(new Vector3(2f, 0f, -0.5f));
        AssertThat(DeliveryPlacer.GridOffset(3, 3, 2, cell)).IsEqual(new Vector3(-2f, 0f, 0.5f));
    }

    [TestCase]
    public static void AnAreaHoldsTheGridValuesAndReadsItsSlotsFromThem()
    {
        var cell = new Vector2(2f, 1f);
        var area = new DeliveryArea(Vector3.Zero, 3, 2, cell, 2f, default);

        AssertThat(area.SlotCount).IsEqual(6);
        for (var slot = 0; slot < area.SlotCount; slot++)
            AssertThat(area.SlotOffset(slot)).IsEqual(DeliveryPlacer.GridOffset(slot, 3, 2, cell));
    }

    [TestCase]
    public static void AnItemGoesOnTheFirstSlotOfAnEmptyArea()
    {
        var area = Row(2);

        var placement = DeliveryPlacer.FindPlacement(area, new float[2], Cube(), NoOccupants);

        AssertThat(placement).IsEqual(new Placement(0, 0f));
    }

    [TestCase]
    public static void ATakenSlotIsSkippedForTheNextFreeGroundSlot()
    {
        var area = Row(2);
        var stackTop = new float[2];
        var standing = Stand(area, CubeOn(0), stackTop);

        var placement = DeliveryPlacer.FindPlacement(area, stackTop, Cube(), [standing]);

        AssertThat(placement).IsEqual(new Placement(1, 0f));
    }

    [TestCase]
    public static void WithTheGroundFullTheItemStacksOnTheLowestStackThatHoldsItUp()
    {
        var area = Row(2);
        var stackTop = new float[2];
        var low = Stand(area, CubeOn(0), stackTop);
        var high = Stand(area, CubeOn(1, 0.8f), stackTop);

        var placement = DeliveryPlacer.FindPlacement(area, stackTop, Cube(), [low, high]);

        AssertThat(placement!.Value.Slot).IsEqual(0);
        AssertThat(placement.Value.Lift).IsEqualApprox(0.5f + DeliveryTuning.StackGap, 0.0001f);
    }

    [TestCase]
    public static void AnItemThatWouldTouchTheCeilingIsRefused()
    {
        var area = Row(1, maxStackHeight: 1f);
        var stackTop = new float[1];
        var below = Stand(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0.5f, 0.5f)], stackTop);

        // 0.5 + the gap + the item's 0.5 is over the 1 m clearance.
        var placement = DeliveryPlacer.FindPlacement(area, stackTop, Cube(), [below]);

        AssertThat(placement).IsNull();
    }

    [TestCase]
    public static void AnItemWiderThanTheStackUnderItIsRefusedRatherThanLeftHanging()
    {
        var area = Row(1);
        var stackTop = new float[1];
        var below = Stand(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0.5f, 0.5f)], stackTop);
        Aabb[] wide = [Box(-0.5f, 0f, -0.25f, 1f, 0.2f, 0.5f)];

        var placement = DeliveryPlacer.FindPlacement(area, stackTop, wide, [below]);

        AssertThat(placement).IsNull();
    }

    [TestCase]
    public static void AShapelessItemCountsAsAPointAndStillTakesAGroundSlot()
    {
        var area = Row(2);

        var placement = DeliveryPlacer.FindPlacement(area, new float[2], [], NoOccupants);

        AssertThat(placement).IsEqual(new Placement(0, 0f));
    }

    [TestCase]
    public static void TheCellsBoundsCoverEveryCellUpToTheStackHeight()
    {
        var area = Row(2, maxStackHeight: 2f, origin: new Vector3(10f, 0f, 0f));

        var bounds = DeliveryPlacer.CellsBounds(area);

        AssertThat(bounds.Position).IsEqual(new Vector3(9f, 0f, -0.5f));
        AssertThat(bounds.Size).IsEqual(new Vector3(2f, 2f, 1f));
    }

    [TestCase]
    public static void TheUnionOfNoBoxesIsAZeroBoxAndOtherwiseHoldsEveryBox()
    {
        AssertThat(DeliveryPlacer.Union(new List<Aabb>()).Size).IsEqual(Vector3.Zero);

        var union = DeliveryPlacer.Union([Box(0f, 0f, 0f, 1f, 1f, 1f), Box(2f, 0f, 0f, 1f, 3f, 1f)]);

        AssertThat(union.Position).IsEqual(Vector3.Zero);
        AssertThat(union.Size).IsEqual(new Vector3(3f, 3f, 1f));
    }

    [TestCase]
    public static void AnItemStandsAtTheMarkerPlusTheSlotOffsetPlusTheLift()
    {
        var position = DeliveryPlacer.WorldPosition(new Vector3(1f, 2f, 3f), new Vector3(0.5f, 0f, -1f), 0.25f);

        AssertThat(position).IsEqual(new Vector3(1.5f, 2.25f, 2f));
    }
}
