using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopHudSheetTest
{
    [TestCase]
    public static void FiguresReadAsTheyStand()
    {
        AssertThat(ShopHudSheet.Money(525)).IsEqual("Money: 525");
        AssertThat(ShopHudSheet.Money(0)).IsEqual("Money: 0");
        AssertThat(ShopHudSheet.Day(4)).IsEqual("Day 4");
    }

    [TestCase]
    public static void TheClockShowsHoursAndMinutesWithTwoDigitsEach()
    {
        AssertThat(ShopHudSheet.Time(0)).IsEqual("00:00");
        AssertThat(ShopHudSheet.Time(480)).IsEqual("08:00");
        AssertThat(ShopHudSheet.Time(495)).IsEqual("08:15");
        AssertThat(ShopHudSheet.Time(1080)).IsEqual("18:00");
    }

    [TestCase]
    public static void UnknownFiguresReadAsDashes()
    {
        AssertThat(ShopHudSheet.Money(null)).IsEqual("Money: -");
        AssertThat(ShopHudSheet.Day(null)).IsEqual("Day -");
        AssertThat(ShopHudSheet.Time(null)).IsEqual("--:--");
    }
}
