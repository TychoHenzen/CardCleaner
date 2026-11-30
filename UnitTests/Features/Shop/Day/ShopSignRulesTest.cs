using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopSignRulesTest
{
    [TestCase]
    public static void TheBoardShowsTheState()
    {
        AssertThat(ShopSignRules.Board(open: true)).IsEqual("OPEN");
        AssertThat(ShopSignRules.Board(open: false)).IsEqual("CLOSED");
    }

    [TestCase]
    public static void TheBoardLightsInTheColourOfTheState()
    {
        AssertThat(ShopSignRules.Colour(open: true)).IsEqual(ShopSignRules.OpenColour);
        AssertThat(ShopSignRules.Colour(open: false)).IsEqual(ShopSignRules.ClosedColour);
        AssertThat(ShopSignRules.OpenColour).IsNotEqual(ShopSignRules.ClosedColour);
    }

    [TestCase]
    public static void ThePromptSaysWhatAClickDoes()
    {
        AssertThat(ShopSignRules.Prompt(open: true)).IsEqual("Close the shop");
        AssertThat(ShopSignRules.Prompt(open: false)).IsEqual("Open the shop");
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
