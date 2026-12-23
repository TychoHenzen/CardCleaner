using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class WholesalePricesTest
{
    private static readonly (string Id, int Price)[] Rows = [("cardboard_box", 5), ("pack", 10), ("booster", 2)];

    [TestCase]
    public static void TheCostOfAProductIsThePriceOfItsRow()
    {
        AssertThat(WholesalePrices.PriceOf("booster", Rows)).IsEqual(2);
        AssertThat(WholesalePrices.PriceOf("pack", Rows)).IsEqual(10);
    }

    [TestCase]
    public static void AProductWithNoRowHasNoCost()
    {
        AssertThat(WholesalePrices.PriceOf("shelf_unit", Rows)).IsNull();
        AssertThat(WholesalePrices.PriceOf("pack", [])).IsNull();
    }

    [TestCase]
    public static void EveryKindOfSealedProductHasItsOwnStableId()
    {
        AssertThat(ProductIds.IdOf(CardContainerKind.Box)).IsEqual("cardboard_box");
        AssertThat(ProductIds.IdOf(CardContainerKind.Pack)).IsEqual("pack");
        AssertThat(ProductIds.IdOf(CardContainerKind.Booster)).IsEqual("booster");
    }
}
