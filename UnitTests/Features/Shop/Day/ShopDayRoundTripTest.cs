using CardCleaner.Scripts.Features.Shop.Day;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

/// <summary>A saved shop day loads back as it was saved, closed at opening time with the takings cleared.</summary>
[TestSuite]
public class ShopDayRoundTripTest
{
    private const string Owner = "ShopDayService";

    [TestCase]
    public static void SaveLoadKeepsDay()
    {
        var first = ShopDayTest.NewDay(500);
        first.OpenShop();
        first.CloseShop();
        first.OpenShop();
        first.CloseShop();
        var save = new NodeSave();
        first.Save(save);

        var second = ShopDayTest.NewDay(500);
        second.Load(save, Owner);

        AssertThat(second.Day).IsEqual(3);
        AssertBool(second.IsOpen).IsFalse();
    }

    [TestCase]
    public static void SaveLoadKeepsDebt()
    {
        var first = ShopDayTest.NewDay(10);
        first.OpenShop();
        first.CloseShop();
        var save = new NodeSave();
        first.Save(save);

        var second = ShopDayTest.NewDay(10);
        second.Load(save, Owner);

        AssertThat(second.Debt).IsEqual(RentBillSource.DefaultRentPerDay - 10);
        AssertThat(second.Day).IsEqual(2);
    }

    [TestCase]
    public static void MidDaySaveRestoresClosedAtOpening()
    {
        var first = ShopDayTest.NewDay(500);
        first.OpenShop();
        first.Tick(100);
        var save = new NodeSave();
        first.Save(save);

        var second = ShopDayTest.NewDay(500);
        var closed = 0;
        var restored = 0;
        second.Closed += _ => closed++;
        second.Restored += () => restored++;
        second.Load(save, Owner);

        AssertBool(second.IsOpen).IsFalse();
        AssertThat(second.MinutesOfDay).IsEqual(second.OpeningMinute);
        AssertThat(closed).IsEqual(0);
        AssertThat(restored).IsEqual(1);
        AssertThat(second.Money!.Balance).IsEqual(500);
    }

    [TestCase]
    public static void RestoreClearsTakingsAndComplaints()
    {
        var day = ShopDayTest.NewDay(500);
        DayReport? report = null;
        day.Closed += r => report = r;
        day.OpenShop();
        day.Money!.Add(40);
        day.Add("too dear");

        day.Restore(5, 12);
        day.OpenShop();
        day.CloseShop();

        AssertThat(report!.Day).IsEqual(5);
        AssertThat(report.Takings).IsEqual(0);
        AssertThat(report.Complaints.Count).IsEqual(0);
        AssertThat(report.Settlement.CarriedIn).IsEqual(12);
    }
}
