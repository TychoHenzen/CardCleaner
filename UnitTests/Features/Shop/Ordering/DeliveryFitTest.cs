using CardCleaner.Scripts.Features.Shop.Ordering;
using Godot;
using static CardCleaner.Tests.Features.Shop.Ordering.DeliveryAreas;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class DeliveryFitTest
{
    private static readonly Vector3 Slot0 = new(-0.5f, 0f, 0f);
    private static readonly Vector3 Slot1 = new(0.5f, 0f, 0f);

    [TestCase]
    public static void AnItemFitsWhereNothingStands()
    {
        var area = Row(2);

        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), Slot0, [])).IsTrue();
    }

    [TestCase]
    public static void AnItemIsRefusedWhereAShapeOfAnOccupantOverlapsAtTheSameHeight()
    {
        var area = Row(2);
        var occupant = Stand(area, CubeOn(0), new float[2]);

        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), Slot0, [occupant])).IsFalse();
        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), Slot1, [occupant])).IsTrue();
    }

    [TestCase]
    public static void AnItemAboveAnOccupantsTopFitsOverIt()
    {
        var area = Row(2);
        var occupant = Stand(area, CubeOn(0), new float[2]);
        var lifted = Slot0 + Vector3.Up * (0.5f + DeliveryTuning.StackGap);

        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), lifted, [occupant])).IsTrue();
    }

    [TestCase]
    public static void ItemsThatOnlyShareAFaceDoNotOverlap()
    {
        var left = Box(0f, 0f, 0f, 1f, 1f, 1f);
        var touching = Box(1f, 0f, 0f, 1f, 1f, 1f);
        var overlapping = Box(0.9f, 0f, 0f, 1f, 1f, 1f);

        AssertThat(DeliveryFit.ShapesOverlap(left, touching)).IsFalse();
        AssertThat(DeliveryFit.ShapesOverlap(left, overlapping)).IsTrue();
    }

    [TestCase]
    public static void AShapelessItemsPointNeverOverlapsAnything()
    {
        var point = Box(0.5f, 0f, 0.5f, 0f, 0f, 0f);

        AssertThat(DeliveryFit.ShapesOverlap(point, Box(0f, 0f, 0f, 1f, 1f, 1f))).IsFalse();
    }

    [TestCase]
    public static void ASlotWhereAShapeReachesPastTheFloorClearanceIsRefused()
    {
        // The clearance spans x 0 to 1 and z -1 to 1 from the marker, so only the second slot's cube is inside.
        var area = Row(2, clearance: new Rect2(0f, -1f, 1f, 2f));

        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), Slot0, [])).IsFalse();
        AssertThat(DeliveryFit.Fits(area, Cube(), DeliveryPlacer.Union(Cube()), Slot1, [])).IsTrue();
    }

    [TestCase]
    public static void AnEmptyClearanceSetsNoLimit()
    {
        var area = Row(2);

        AssertThat(DeliveryFit.Fits(area, [Box(40f, 0f, 40f, 1f, 1f, 1f)], Box(40f, 0f, 40f, 1f, 1f, 1f), Slot0, []))
            .IsTrue();
    }

    [TestCase]
    public static void AStackedItemMayOverhangItsSupportByTheToleranceOnly()
    {
        var area = Row(1);
        var stackTop = new float[1];
        var below = Stand(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0.5f, 0.5f)], stackTop);
        var offset = Vector3.Up * (0.5f + DeliveryTuning.StackGap);
        Aabb[] withinTolerance = [Box(-0.29f, 0f, -0.25f, 0.58f, 0.1f, 0.5f)];
        Aabb[] pastTolerance = [Box(-0.35f, 0f, -0.25f, 0.7f, 0.1f, 0.5f)];

        AssertThat(DeliveryFit.Supported(area, withinTolerance, offset, 0.5f, [below])).IsTrue();
        AssertThat(DeliveryFit.Supported(area, pastTolerance, offset, 0.5f, [below])).IsFalse();
    }

    [TestCase]
    public static void ASupportWhoseTopIsNotTheStackTopHoldsNothingUp()
    {
        var area = Row(1);
        var below = Stand(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0.2f, 0.5f)], new float[1]);

        AssertThat(DeliveryFit.Supported(area, Cube(), Vector3.Up * 0.52f, 0.5f, [below])).IsFalse();
    }
}
