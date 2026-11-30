using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopSignRulesTest
{
    [TestCase]
    public static void TheFaceFollowsTheDay()
    {
        var day = ShopDayTest.NewDay(500);

        AssertBool(ReferenceEquals(ShopSignRules.Face(null), ShopSignFace.Closed)).IsTrue();
        AssertBool(ReferenceEquals(ShopSignRules.Face(day), ShopSignFace.Closed)).IsTrue();
        day.OpenShop();
        AssertBool(ReferenceEquals(ShopSignRules.Face(day), ShopSignFace.Open)).IsTrue();
    }

    // The board shows the state; the prompt says what a click does.
    [TestCase]
    public static void EachFaceShowsTheStateAndOffersTheOtherOne()
    {
        AssertThat(ShopSignFace.Open.Board).IsEqual("OPEN");
        AssertThat(ShopSignFace.Open.Prompt).IsEqual("Close the shop");
        AssertThat(ShopSignFace.Closed.Board).IsEqual("CLOSED");
        AssertThat(ShopSignFace.Closed.Prompt).IsEqual("Open the shop");
        AssertThat(ShopSignFace.Open.Colour).IsNotEqual(ShopSignFace.Closed.Colour);
    }

    [TestCase]
    public static void ToggleOpensAClosedShop()
    {
        var day = ShopDayTest.NewDay(500);

        ShopSignRules.Toggle(day);

        AssertBool(day.IsOpen).IsTrue();
        AssertThat(day.Day).IsEqual(1);
    }

    [TestCase]
    public static void ToggleClosesAnOpenShopAndSettlesTheDay()
    {
        var day = ShopDayTest.NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;
        day.OpenShop();

        ShopSignRules.Toggle(day);

        AssertBool(day.IsOpen).IsFalse();
        AssertThat(closed).IsEqual(1);
        AssertThat(day.Day).IsEqual(2);
        AssertThat(day.Money!.Balance).IsEqual(500 - RentBillSource.DefaultRentPerDay);
    }
}
