using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Checkout;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
public class TrayLayoutTest
{
    private const float Tolerance = 0.0001f;
    private const float DefaultHeight = 0.06f;

    [TestCase]
    public void ItemsTakeTheSpotsInTurnAndStackWhenTheySharedOne()
    {
        var tray = TrayLayouts.Create();

        var placed = tray.Lay(Items(3), new IStockLook?[3], 2).Placements;

        AssertThat(placed.Select(p => p.Spot).ToArray()).ContainsExactly(0, 1, 0);
        AssertThat(placed.All(p => p.OnSpot)).IsTrue();
        AssertThat(placed[0].Lift).IsEqual(0f);
        AssertThat(placed[1].Lift).IsEqual(0f);
        AssertThat(placed[2].Lift).IsEqualApprox(DefaultHeight + TrayLayouts.StackGap, Tolerance);
    }

    [TestCase]
    public void ACounterWithNoSpotsStacksEverythingOnOne()
    {
        var tray = TrayLayouts.Create();

        var placed = tray.Lay(Items(2), new IStockLook?[2], 0).Placements;

        AssertThat(placed.Select(p => p.Spot).ToArray()).ContainsExactly(0, 0);
        AssertThat(placed.Select(p => p.OnSpot).ToArray()).ContainsExactly(false, false);
        AssertThat(placed[1].Lift).IsEqualApprox(DefaultHeight + TrayLayouts.StackGap, Tolerance);
    }

    [TestCase]
    public void ACopyStacksByItsOwnHeight()
    {
        var tray = TrayLayouts.Create();
        var look = new FakeLook(new Vector3(0.3f, 0.2f, 0.25f));

        var placed = tray.Lay(Items(3), new IStockLook?[] { look, null, null }, 1).Placements;

        AssertThat(ReferenceEquals(placed[0].Look, look)).IsTrue();
        AssertThat(placed[1].Look).IsNull();
        AssertThat(placed[1].Lift).IsEqualApprox(0.2f + TrayLayouts.StackGap, Tolerance);
    }

    [TestCase]
    public void ACopyNoItemClaimsIsSpareAndOneThatDoesIsNot()
    {
        var tray = TrayLayouts.Create();
        var used = new FakeLook(Vector3.One);
        var spare = new FakeLook(Vector3.One);

        var laid = tray.Lay(Items(1), new IStockLook?[] { used, spare, null }, 1);

        AssertThat(laid.Spare.Count).IsEqual(1);
        AssertThat(ReferenceEquals(laid.Spare[0], spare)).IsTrue();
        AssertThat(ReferenceEquals(laid.Placements[0].Look, used)).IsTrue();
    }

    [TestCase]
    public void BaggingTheBottomOfAStackSettlesEveryItemAboveItByItsHeightAndGap()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(3), new IStockLook?[3], 1);

        var scan = tray.Scan(0)!.Value;

        AssertThat(scan.Settles.Select(s => s.ItemId).ToArray()).ContainsExactly(1, 2);
        AssertThat(scan.Settles.All(s => MathF.Abs(s.Drop - (DefaultHeight + TrayLayouts.StackGap)) < Tolerance))
            .IsTrue();
    }

    [TestCase]
    public void BaggingTheTopOfAStackSettlesNothing()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(3), new IStockLook?[3], 1);

        AssertThat(tray.Scan(2)!.Value.Settles.Count).IsEqual(0);
    }

    [TestCase]
    public void AnItemAlreadyBaggedIsNotSettledByALaterOne()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(3), new IStockLook?[3], 1);
        tray.Scan(1);

        var scan = tray.Scan(0)!.Value;

        AssertThat(scan.Settles.Select(s => s.ItemId).ToArray()).ContainsExactly(2);
    }

    [TestCase]
    public void ItemsStackedOnAnotherSpotDoNotSettle()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(4), new IStockLook?[4], 2);

        AssertThat(tray.Scan(0)!.Value.Settles.Select(s => s.ItemId).ToArray()).ContainsExactly(2);
    }

    [TestCase]
    public void AnUnknownItemIsNotOnTheTray()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(1), new IStockLook?[1], 1);

        AssertThat(tray.Scan(9)).IsNull();
    }

    [TestCase]
    public void ClearForgetsEveryItem()
    {
        var tray = TrayLayouts.Create();
        tray.Lay(Items(2), new IStockLook?[2], 1);

        tray.Clear();

        AssertThat(tray.Scan(0)).IsNull();
    }

    private static CheckoutItem[] Items(int count) =>
        Enumerable.Range(0, count).Select(id => new CheckoutItem(id, 3)).ToArray();

    private sealed class FakeLook(Vector3 size) : IStockLook
    {
        public Vector3 Size { get; } = size;
    }
}
