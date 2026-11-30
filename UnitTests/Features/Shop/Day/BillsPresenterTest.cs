using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class BillsPresenterTest
{
    [TestCase]
    public static void RefreshReadsTheLinesAndTheTotalOfTheShopsDay()
    {
        var book = new FakeBillBook();
        book.Set(1, new BillLine("Rent", 40), new BillLine("Power", 12));
        var page = new BillsPresenter { Bills = book, DayService = ShopDayTest.NewDay(500) };
        var changes = 0;
        page.Changed += () => changes++;

        page.Refresh();

        AssertThat(changes).IsEqual(1);
        AssertThat(page.Title).IsEqual("Day 1");
        AssertThat(RowsOf(page)).IsEqual("Rent=40,Power=12");
        AssertThat(page.EmptyText).IsEqual("");
        AssertThat(page.TotalText).IsEqual("Total: 52");
    }

    [TestCase]
    public static void ADayWithoutBillsShowsTheMessage()
    {
        var page = new BillsPresenter { Bills = new FakeBillBook(), DayService = ShopDayTest.NewDay(500) };

        page.Refresh();

        AssertThat(page.Rows.Count).IsEqual(0);
        AssertThat(page.EmptyText).IsEqual(BillsSheet.EmptyMessage);
        AssertThat(page.TotalText).IsEqual("");
    }

    [TestCase]
    public static void NothingShowsUntilTheBookAndTheDayAreKnown()
    {
        var page = new BillsPresenter { Bills = new FakeBillBook() };
        var changes = 0;
        page.Changed += () => changes++;

        page.Refresh();

        AssertThat(changes).IsEqual(0);
        AssertThat(page.Title).IsEqual("");
    }

    [TestCase]
    public static void OpeningClosingAndRestoringTheShopRefreshThePage()
    {
        var book = new FakeBillBook();
        book.Set(2, new BillLine("Rent", 40), new BillLine("Power", 9));
        var day = ShopDayTest.NewDay(500);
        var page = new BillsPresenter { Bills = book, DayService = day };

        day.OpenShop();
        AssertThat(page.Title).IsEqual("Day 1");

        day.CloseShop();
        AssertThat(page.Title).IsEqual("Day 2");
        AssertThat(page.TotalText).IsEqual("Total: 49");

        day.Restore(5, 0);
        AssertThat(page.Title).IsEqual("Day 5");
    }

    [TestCase]
    public static void TheClockNeverRebuildsThePage()
    {
        var day = ShopDayTest.NewDay(500);
        var page = new BillsPresenter { Bills = new FakeBillBook(), DayService = day };
        day.OpenShop();
        var changes = 0;
        page.Changed += () => changes++;

        day.Tick(30);

        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public static void DetachedStopsListeningAndAttachListensAgain()
    {
        var day = ShopDayTest.NewDay(500);
        var page = new BillsPresenter { Bills = new FakeBillBook(), DayService = day };
        var changes = 0;
        page.Changed += () => changes++;

        page.Detach();
        day.OpenShop();
        AssertThat(changes).IsEqual(0);

        page.Attach();
        day.CloseShop();
        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public static void ResolveTakesTheBookAndTheDay()
    {
        var book = new FakeBillBook();
        var day = ShopDayTest.NewDay(500);
        var services = new ServiceHost();
        services.Container.RegisterSingleton<IDailyBillBook>(book);
        services.Container.RegisterSingleton<IShopDayService>(day);
        var page = new BillsPresenter();

        page.Resolve(services);

        AssertBool(ReferenceEquals(page.Bills, book)).IsTrue();
        AssertBool(ReferenceEquals(page.DayService, day)).IsTrue();
    }

    private static string RowsOf(IBillsPresenter page) =>
        string.Join(",", page.Rows.Select(row => $"{row.Name}={row.Amount}"));

    private sealed class FakeBillBook : IDailyBillBook
    {
        private readonly Dictionary<int, BillLine[]> _lines = new();

        public void Set(int day, params BillLine[] lines) => _lines[day] = lines;

        public IReadOnlyList<BillLine> LinesFor(int day) =>
            _lines.TryGetValue(day, out var lines) ? lines : Array.Empty<BillLine>();

        public int TotalFor(int day) => LinesFor(day).Sum(line => line.Amount);
    }
}
