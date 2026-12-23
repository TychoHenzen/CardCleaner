using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Pricing;

namespace CardCleaner.Tests.Features.Shop.Pricing;

[TestSuite]
public class PriceDialogTest
{
    [TestCase]
    public void ADialogStartsClosedWithNoStock()
    {
        IPriceDialog dialog = PriceDialogs.Create();

        AssertThat(dialog.IsOpen).IsFalse();
        AssertThat(dialog.Stock).IsNull();
    }

    [TestCase]
    public void OpeningStartsTheEntryAtTheStockPriceAndAsksForTheCursorOnce()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        var first = new Stock { Price = 5 };
        var second = new Stock { Price = 9 };

        AssertThat(dialog.Open(first, out var firstEntry)).IsTrue();
        AssertThat(dialog.Open(second, out var secondEntry)).IsFalse();

        AssertThat(firstEntry).IsEqual(5);
        AssertThat(secondEntry).IsEqual(9);
        AssertThat(dialog.Stock).IsSame(second);
    }

    [TestCase]
    public void TheEntryStartsInsideTheAllowedRange()
    {
        IPriceDialog dialog = PriceDialogs.Create();

        dialog.Open(new Stock { Price = 0 }, out var low);
        dialog.Open(new Stock { Price = 50000 }, out var high);

        AssertThat(low).IsEqual(ShopPrice.Min);
        AssertThat(high).IsEqual(ShopPrice.Max);
    }

    [TestCase]
    public void ClosingActsOnceAndForgetsTheStock()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        AssertThat(dialog.Close()).IsFalse();
        dialog.Open(new Stock(), out _);

        AssertThat(dialog.Close()).IsTrue();
        AssertThat(dialog.IsOpen).IsFalse();
        AssertThat(dialog.Stock).IsNull();
        AssertThat(dialog.Close()).IsFalse();
    }

    [TestCase]
    public void TheCloseActionClosesOnlyAnOpenDialog()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        AssertThat(dialog.ClosesOn(true)).IsFalse();

        dialog.Open(new Stock(), out _);

        AssertThat(dialog.ClosesOn(true)).IsTrue();
        AssertThat(dialog.ClosesOn(false)).IsFalse();
    }

    [TestCase]
    public void TheFiguresFollowTheEntryAndAreBlankWhileClosed()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        AssertThat(dialog.Figures(5)).IsEqual(string.Empty);
        dialog.Open(new Stock { MarketValue = 4, UnitCost = 2 }, out _);

        AssertThat(dialog.Figures(5)).IsEqual(string.Join("\n", PricingSheet.Lines(4, 2, 5)));
        AssertThat(dialog.Figures(0)).IsEqual(string.Join("\n", PricingSheet.Lines(4, 2, ShopPrice.Min)));
    }

    [TestCase]
    public void TheMarketButtonUsesTheMarketPriceOrKeepsTheEntryWhileClosed()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        AssertThat(dialog.MarketEntry(7)).IsEqual(7d);

        dialog.Open(new Stock { MarketValue = 4 }, out _);

        AssertThat(dialog.MarketEntry(7)).IsEqual(4d);
    }

    [TestCase]
    public void ApplyingSetsTheClampedEntryAndDoesNothingWhileClosed()
    {
        IPriceDialog dialog = PriceDialogs.Create();
        var stock = new Stock();
        dialog.Apply(8);
        AssertThat(stock.SetPrices.Count).IsEqual(0);

        dialog.Open(stock, out _);
        dialog.Apply(8);
        dialog.Apply(-3);
        dialog.Apply(99999);

        AssertThat(stock.SetPrices).ContainsExactly(8, ShopPrice.Min, ShopPrice.Max);
    }

    private sealed class Stock : IPricedStock
    {
        public List<int> SetPrices { get; } = new();

        public string ItemName => "Booster";

        public string Scope => "The price applies to every booster in the shop.";

        public int MarketValue { get; init; } = 4;

        public int? UnitCost { get; init; } = 2;

        public int Price { get; init; } = 5;

        public void SetPrice(int price) => SetPrices.Add(price);
    }
}
