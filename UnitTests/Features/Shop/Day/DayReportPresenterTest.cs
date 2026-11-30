using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class DayReportPresenterTest
{
    [TestCase]
    public static void ClosingTheDayShowsItsReportAndClaimsTheCursor()
    {
        var day = ShopDayTest.NewDay(500);
        var cursor = new FakeCursor();
        var panel = new DayReportPresenter { DayService = day, Cursor = cursor };
        DayReport? closed = null;
        day.Closed += report => closed = report;

        day.OpenShop();
        day.CloseShop();

        AssertBool(panel.IsShown).IsTrue();
        AssertThat(panel.Title).IsEqual(DayReportSheet.Title(closed!));
        AssertBool(panel.Figures.SequenceEqual(DayReportSheet.Figures(closed!))).IsTrue();
        AssertBool(panel.Complaints.SequenceEqual(DayReportSheet.Complaints(closed!))).IsTrue();
        AssertThat(cursor.Log).ContainsExactly("claim");
        AssertBool(ReferenceEquals(cursor.Owners[0], panel)).IsTrue();
    }

    [TestCase]
    public static void NothingIsShownBeforeTheFirstReport()
    {
        var panel = new DayReportPresenter();

        AssertBool(panel.IsShown).IsFalse();
        AssertThat(panel.Title).IsEqual("");
        AssertThat(panel.Figures.Count).IsEqual(0);
        AssertThat(panel.Complaints.Count).IsEqual(0);
    }

    // A screen that holds the cursor (the PC, the payment screen) closes on Showing, before the report claims it.
    [TestCase]
    public static void ShowingIsRaisedBeforeTheCursorIsClaimed()
    {
        var cursor = new FakeCursor();
        var panel = new DayReportPresenter { Cursor = cursor };
        panel.Showing += () => cursor.Log.Add("showing");

        panel.Show(ReportFor(1));

        AssertThat(cursor.Log).ContainsExactly("showing", "claim");
    }

    [TestCase]
    public static void DismissHidesTheReportAndReleasesTheCursorOnce()
    {
        var cursor = new FakeCursor();
        var panel = new DayReportPresenter { Cursor = cursor };
        var released = 0;
        panel.Released += () => released++;
        panel.Show(ReportFor(1));

        panel.Dismiss();
        panel.Dismiss();

        AssertBool(panel.IsShown).IsFalse();
        AssertThat(released).IsEqual(1);
        AssertThat(cursor.Log).ContainsExactly("claim", "release");
        AssertBool(ReferenceEquals(cursor.Owners[1], panel)).IsTrue();
    }

    [TestCase]
    public static void ASecondReportReplacesTheFirst()
    {
        var panel = new DayReportPresenter();

        panel.Show(ReportFor(1));
        panel.Show(ReportFor(2));

        AssertThat(panel.Title).IsEqual("Day 2 closed");
    }

    [TestCase]
    public static void DetachWhileShownEndsTheReportAndStopsListening()
    {
        var day = ShopDayTest.NewDay(500);
        var cursor = new FakeCursor();
        var panel = new DayReportPresenter { DayService = day, Cursor = cursor };
        var released = 0;
        panel.Released += () => released++;
        panel.Show(ReportFor(1));

        panel.Detach();
        AssertBool(panel.IsShown).IsFalse();
        day.OpenShop();
        day.CloseShop();
        panel.Dismiss();

        AssertBool(panel.IsShown).IsFalse();
        AssertThat(released).IsEqual(1);
        AssertThat(cursor.Log).ContainsExactly("claim", "release");
        AssertThat(panel.Title).IsEqual("Day 1 closed");

        panel.Attach();
        day.OpenShop();
        day.CloseShop();

        AssertThat(panel.Title).IsEqual("Day 2 closed");
    }

    [TestCase]
    public static void DetachWhileHiddenReleasesNothing()
    {
        var cursor = new FakeCursor();
        var panel = new DayReportPresenter { Cursor = cursor };
        var released = 0;
        panel.Released += () => released++;

        panel.Detach();

        AssertThat(released).IsEqual(0);
        AssertThat(cursor.Log.Count).IsEqual(0);
    }

    [TestCase]
    public static void ResolveTakesTheDayAndTheCursor()
    {
        var day = ShopDayTest.NewDay(500);
        var cursor = new FakeCursor();
        var services = new ServiceHost();
        services.Container.RegisterSingleton<IShopDayService>(day);
        services.Container.RegisterSingleton<ICursorOwner>(cursor);
        var panel = new DayReportPresenter();

        panel.Resolve(services);

        AssertBool(ReferenceEquals(panel.DayService, day)).IsTrue();
        AssertBool(ReferenceEquals(panel.Cursor, cursor)).IsTrue();
    }

    private static DayReport ReportFor(int day) =>
        new(day, 0, new BillSettlement(0, 0, 0, 0, Array.Empty<BillLine>()), Array.Empty<(string Reason, int Count)>());

    // Records each claim and release, with the owner, in the order they happen.
    private sealed class FakeCursor : ICursorOwner
    {
        public List<string> Log { get; } = new();

        public List<object> Owners { get; } = new();

        public void Claim(object owner)
        {
            Log.Add("claim");
            Owners.Add(owner);
        }

        public void Release(object owner)
        {
            Log.Add("release");
            Owners.Add(owner);
        }

        public bool HasClaimOtherThan(object owner) => false;
    }
}
