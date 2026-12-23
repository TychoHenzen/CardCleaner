using CardCleaner.Scripts.Features.Shop.Ordering;
using Godot;
using static CardCleaner.Tests.Features.Shop.Ordering.DeliveryAreas;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class DeliveryOccupantsTest
{
    [TestCase]
    public static void AnItemOnACellRaisesItsStackTopAndReportsItsHeightRange()
    {
        var area = Row(2);
        var stackTop = new float[2];

        var occupant = DeliveryOccupants.Absorb(area, CubeOn(0), 0f, stackTop)!.Value;

        AssertThat(stackTop[0]).IsEqualApprox(0.5f, 0.0001f);
        AssertThat(stackTop[1]).IsEqual(0f);
        AssertThat(occupant.Bottom).IsEqual(0f);
        AssertThat(occupant.Top).IsEqualApprox(0.5f, 0.0001f);
    }

    [TestCase]
    public static void AnItemOverTwoCellsRaisesBoth()
    {
        var area = Row(2);
        var stackTop = new float[2];

        DeliveryOccupants.Absorb(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0.4f, 0.5f)], 0f, stackTop);

        AssertThat(stackTop[0]).IsEqualApprox(0.4f, 0.0001f);
        AssertThat(stackTop[1]).IsEqualApprox(0.4f, 0.0001f);
    }

    [TestCase]
    public static void AnItemOffEveryCellIsNoOccupant()
    {
        var area = Row(2);
        var stackTop = new float[2];

        var occupant = DeliveryOccupants.Absorb(area, [Box(5f, 0f, 5f, 0.5f, 0.5f, 0.5f)], 0f, stackTop);

        AssertThat(occupant).IsNull();
        AssertThat(stackTop[0] + stackTop[1]).IsEqual(0f);
    }

    [TestCase]
    public static void AnItemThatFellBelowTheGroundHoldsNothingWhateverItsFootprint()
    {
        var area = Row(2);
        var stackTop = new float[2];

        var occupant = DeliveryOccupants.Absorb(area, [Box(-0.75f, -3f, -0.25f, 0.5f, 0.5f, 0.5f)], -3f, stackTop);

        AssertThat(occupant).IsNull();
        AssertThat(stackTop[0]).IsEqual(0f);
    }

    [TestCase]
    public static void AFlatItemStillRaisesTheStackByTheMinimumHeight()
    {
        var area = Row(1);
        var stackTop = new float[1];

        DeliveryOccupants.Absorb(area, [Box(-0.25f, 0f, -0.25f, 0.5f, 0f, 0.5f)], 0f, stackTop);

        AssertThat(stackTop[0]).IsEqualApprox(DeliveryTuning.MinItemHeight, 0.0001f);
    }

    [TestCase]
    public static void AnItemsBottomNeverSitsBelowItsFeet()
    {
        Aabb[] reachesDown = [Box(0f, -0.2f, 0f, 1f, 1f, 1f), Box(0f, 0.1f, 0f, 1f, 1f, 1f)];

        AssertThat(DeliveryOccupants.ItemBottom(reachesDown, 0f)).IsEqual(0f);
        AssertThat(DeliveryOccupants.ItemBottom(reachesDown, -1f)).IsEqualApprox(-0.2f, 0.0001f);
        AssertThat(DeliveryOccupants.ItemBottom([], 0.7f)).IsEqualApprox(0.7f, 0.0001f);
    }

    [TestCase]
    public static void ACellTouchedOnlyAlongItsEdgeIsNotOverlapped()
    {
        var cell = new Vector3(0f, 0f, 0f);
        var size = new Vector2(1f, 1f);

        AssertThat(DeliveryOccupants.TouchesCell(new Rect2(-0.5f, -0.5f, 1f, 1f), cell, size)).IsTrue();
        AssertThat(DeliveryOccupants.TouchesCell(new Rect2(0.5f, -0.5f, 1f, 1f), cell, size)).IsFalse();
        AssertThat(DeliveryOccupants.TouchesCell(new Rect2(0.4f, -0.5f, 1f, 1f), cell, size)).IsTrue();
    }
}
