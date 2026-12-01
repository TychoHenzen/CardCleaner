using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopDayTest
{
    private const int RentAmount = RentBillSource.DefaultRentPerDay;

    [TestCase]
    public static void ClockBuildsFromTheGivenMinutes()
    {
        var day = new ShopDay(openingMinutes: 600, closingMinutes: 660, dayLengthSeconds: 60);

        day.OpenShop();
        AssertThat(day.MinutesOfDay).IsEqual(600);

        day.Tick(30);
        AssertThat(day.MinutesOfDay).IsEqual(630);
    }

    [TestCase]
    public static void OpeningAndClosingMinutesAreWholeMinutes()
    {
        var day = new ShopDay(openingMinutes: 600.7f, closingMinutes: 660.2f, dayLengthSeconds: 60);

        AssertThat(day.OpeningMinute).IsEqual(600);
        AssertThat(day.ClosingMinute).IsEqual(660);

        var defaults = new ShopDay();
        AssertThat(defaults.OpeningMinute).IsEqual(480);
        AssertThat(defaults.ClosingMinute).IsEqual(1080);
    }

    [TestCase]
    public static void CloseChargesRentOnceAndAdvancesDay()
    {
        var day = NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.CloseShop();
        day.CloseShop();

        AssertThat(day.Money!.Balance).IsEqual(500 - RentAmount);
        AssertThat(day.Day).IsEqual(2);
        AssertThat(closed).IsEqual(1);
    }

    [TestCase]
    public static void SecondDayChargesRentAgain()
    {
        var day = NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.CloseShop();
        day.OpenShop();
        day.CloseShop();

        AssertThat(day.Money!.Balance).IsEqual(500 - 2 * RentAmount);
        AssertThat(day.Day).IsEqual(3);
        AssertThat(closed).IsEqual(2);
    }

    [TestCase]
    public static void TakingsCountOnlyIncreasesWhileOpen()
    {
        var day = NewDay(500);

        day.OpenShop();
        day.Money!.Add(30);
        day.Money.TrySpend(10);
        AssertThat(day.Takings).IsEqual(30);

        day.CloseShop();
        AssertThat(day.Takings).IsEqual(0);

        day.Money.Add(25);
        AssertThat(day.Takings).IsEqual(0);

        day.OpenShop();
        AssertThat(day.Takings).IsEqual(0);
    }

    [TestCase]
    public static void ReplacedMoneyIsTheOnlyOneCounted()
    {
        var day = NewDay(500);
        var old = day.Money!;
        var replacement = new MoneyAccount(200);
        day.Money = replacement;

        day.OpenShop();
        old.Add(50);
        replacement.Add(20);

        AssertThat(day.Takings).IsEqual(20);
    }

    [TestCase]
    public static void ShortBalanceNeverGoesNegative()
    {
        var day = NewDay(10);
        DayReport? report = null;
        day.Closed += r => report = r;

        day.OpenShop();
        day.CloseShop();

        AssertThat(day.Money!.Balance).IsEqual(0);
        AssertThat(report!.Settlement.Unpaid).IsEqual(RentAmount - 10);
        AssertThat(day.Debt).IsEqual(RentAmount - 10);
    }

    [TestCase]
    public static void DebtIsChargedFirstNextDay()
    {
        var day = NewDay(10);
        DayReport? report = null;
        day.Closed += r => report = r;

        day.OpenShop();
        day.CloseShop();

        day.Money!.Add(100);
        day.OpenShop();
        day.CloseShop();

        AssertThat(day.Money.Balance).IsEqual(100 - (RentAmount - 10) - RentAmount);
        AssertThat(day.Debt).IsEqual(0);
        AssertThat(report!.Settlement.CarriedIn).IsEqual(RentAmount - 10);
    }

    [TestCase]
    public static void DebtKeepsCarryingWhileUnpaid()
    {
        var day = NewDay(0);

        day.OpenShop();
        day.CloseShop();
        AssertThat(day.Debt).IsEqual(RentAmount);

        day.OpenShop();
        day.CloseShop();
        AssertThat(day.Debt).IsEqual(2 * RentAmount);
    }

    [TestCase]
    public static void CloseWithoutMoneyOrBillsKeepsTheShopOpen()
    {
        var day = new ShopDay();
        var closed = 0;
        day.Closed += _ => closed++;
        AssertThat(day.CanSettle).IsFalse();

        day.OpenShop();
        day.CloseShop();

        AssertThat(day.IsOpen).IsTrue();
        AssertThat(day.Day).IsEqual(1);
        AssertThat(closed).IsEqual(0);
    }

    [TestCase]
    public static void TickClosesAtClosingTime()
    {
        var day = NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.Tick(600);

        AssertThat(closed).IsEqual(1);
        AssertThat(day.IsOpen).IsFalse();
    }

    [TestCase]
    public static void TickWhileClosedDoesNothing()
    {
        var day = NewDay(500);
        var times = 0;
        day.TimeChanged += (_, _) => times++;

        day.Tick(120);

        AssertThat(day.MinutesOfDay).IsEqual(480);
        AssertThat(times).IsEqual(0);
    }

    [TestCase]
    public static void TimeChangedFiresOncePerNewMinute()
    {
        var day = new ShopDay(openingMinutes: 600, closingMinutes: 660, dayLengthSeconds: 60);
        var minutes = new List<int>();
        day.TimeChanged += (_, minute) => minutes.Add(minute);

        day.OpenShop();
        day.Tick(0.5);
        day.Tick(0.6);
        day.Tick(0.2);

        AssertThat(minutes).ContainsExactly(600, 601);
    }

    [TestCase]
    public static void ClosingTimeWhileReportOpenChargesOnce()
    {
        var day = NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.Tick(600);
        day.CloseShop();

        AssertThat(closed).IsEqual(1);
        AssertThat(day.Money!.Balance).IsEqual(500 - RentAmount);
        AssertThat(day.Day).IsEqual(2);
    }

    [TestCase]
    public static void ManualCloseThenClockTickChargesOnce()
    {
        var day = NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.CloseShop();
        day.Tick(600);

        AssertThat(closed).IsEqual(1);
        AssertThat(day.Money!.Balance).IsEqual(500 - RentAmount);
        AssertThat(day.Day).IsEqual(2);
    }

    [TestCase]
    public static void ComplaintsAppearInReportAndResetNextDay()
    {
        var day = NewDay(500);
        var reports = new List<DayReport>();
        day.Closed += reports.Add;

        day.OpenShop();
        day.Add("no stock");
        day.Add("no stock");
        day.CloseShop();

        AssertThat(reports[0].Complaints.Count).IsEqual(1);
        AssertThat(reports[0].Complaints[0].Reason).IsEqual("no stock");
        AssertThat(reports[0].Complaints[0].Count).IsEqual(2);

        day.OpenShop();
        day.CloseShop();

        AssertThat(reports[1].Complaints.Count).IsEqual(0);
    }

    [TestCase]
    public static void ReportCarriesTheDayAndItsTakings()
    {
        var day = NewDay(500);
        DayReport? report = null;
        day.Closed += r => report = r;

        day.OpenShop();
        day.Money!.Add(70);
        day.CloseShop();

        AssertThat(report!.Day).IsEqual(1);
        AssertThat(report.Takings).IsEqual(70);
    }

    internal static ShopDay NewDay(int startingBalance) =>
        new()
        {
            Money = new MoneyAccount(startingBalance),
            Bills = new DailyBillBook(new IDailyBillSource[] { new RentBillSource() }),
        };
}
