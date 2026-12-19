using CardCleaner.Scripts.Features.Shop.Customers;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class ShelfOfferRulesTest
{
    [TestCase]
    public static void AStockedLevelWithATagIsOneOfferAtTheTagPrice()
    {
        var offer = ShelfOfferRules.For("/root/shelf/level", 1, 6, 4);

        AssertThat(offer).IsEqual(new ShelfOffer("/root/shelf/level", 6, 4));
    }

    [TestCase]
    public static void ALevelWithNoPriceTagIsNoOffer()
    {
        AssertBool(ShelfOfferRules.For("id", 1, null, null).HasValue).IsFalse();
    }

    [TestCase]
    public static void AnEmptyLevelIsNoOffer()
    {
        AssertBool(ShelfOfferRules.For("id", 0, 4, 4).HasValue).IsFalse();
    }

    [TestCase(0)]
    [TestCase(-3)]
    public static void StockWithNoMarketValueIsNoOffer(int market)
    {
        AssertBool(ShelfOfferRules.For("id", 2, 4, market).HasValue).IsFalse();
    }
}
