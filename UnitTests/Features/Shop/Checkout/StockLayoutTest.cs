using System;
using CardCleaner.Scripts.Features.Shop.Checkout;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
public class StockLayoutTest
{
    private const float Tolerance = 0.0001f;
    private static readonly Vector3 CardSize = new(0.32f, 0.45f, 0.005f);

    [TestCase]
    public void AFlatItemIsLaidOnItsWidestFaceWithItsBaseAtTheOrigin()
    {
        var bounds = new Aabb(new Vector3(0.3f, -2f, 0.1f) - CardSize / 2f, CardSize);

        var laid = StockLayout.Plan(bounds);

        AssertThat(laid.Size.IsEqualApprox(new Vector3(CardSize.X, CardSize.Z, CardSize.Y))).IsTrue();
        var placed = laid.Placed * bounds;
        AssertThat(MathF.Abs(placed.Position.Y)).IsLess(Tolerance);
        AssertThat(MathF.Abs(placed.GetCenter().X)).IsLess(Tolerance);
        AssertThat(MathF.Abs(placed.GetCenter().Z)).IsLess(Tolerance);
    }

    [TestCase]
    public void ABoxStaysUpright()
    {
        var size = new Vector3(0.3f, 0.2f, 0.25f);

        var laid = StockLayout.Plan(new Aabb(-size / 2f, size));

        AssertThat(laid.Size.IsEqualApprox(size)).IsTrue();
    }

    [TestCase]
    public void AnItemThinnestAlongYIsAlreadyFlat()
    {
        var size = new Vector3(0.4f, 0.01f, 0.3f);

        var laid = StockLayout.Plan(new Aabb(-size / 2f, size));

        AssertThat(laid.Size.IsEqualApprox(size)).IsTrue();
    }

    [TestCase]
    public void AnItemThinnestAlongXIsTurnedOntoItsWidestFace()
    {
        var size = new Vector3(0.005f, 0.45f, 0.32f);

        var laid = StockLayout.Plan(new Aabb(-size / 2f, size));

        AssertThat(laid.Size.IsEqualApprox(new Vector3(size.Y, size.X, size.Z))).IsTrue();
    }

    [TestCase]
    public void MergeIsTheBoxAroundEveryBox()
    {
        var merged = StockLayout.Merge(new[]
        {
            new Aabb(Vector3.Zero, Vector3.One),
            new Aabb(new Vector3(2f, -1f, 0f), Vector3.One),
        });

        AssertThat(merged.Position.IsEqualApprox(new Vector3(0f, -1f, 0f))).IsTrue();
        AssertThat(merged.End.IsEqualApprox(new Vector3(3f, 1f, 1f))).IsTrue();
    }

    [TestCase]
    public void MergeOfOneBoxIsThatBox()
    {
        var box = new Aabb(Vector3.One, new Vector3(2f, 3f, 4f));

        AssertThat(StockLayout.Merge(new[] { box })).IsEqual(box);
    }
}
