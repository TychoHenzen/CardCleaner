using System;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Day;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopDaySaveTest
{
    private const string Owner = "ShopDayService";

    [TestCase]
    public static void SaveRunsAfterTheDayAdvances()
    {
        var day = ShopDayTest.NewDay(10);
        var seenDay = 0;
        var seenDebt = -1;
        var seenBalance = -1;
        var save = new FakeSaveGame(() =>
        {
            seenDay = day.Day;
            seenDebt = day.Debt;
            seenBalance = day.Money!.Balance;
            return true;
        });
        day.SaveCommand = save;

        day.OpenShop();
        day.CloseShop();

        AssertThat(save.Calls).IsEqual(1);
        AssertThat(seenDay).IsEqual(2);
        AssertThat(seenDebt).IsEqual(RentBillSource.DefaultRentPerDay - 10);
        AssertThat(seenBalance).IsEqual(0);
    }

    [TestCase]
    public static void SaveFailureStillRaisesClosed()
    {
        var day = ShopDayTest.NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;
        var save = new FakeSaveGame(() => false);
        day.SaveCommand = save;

        day.OpenShop();
        day.CloseShop();

        AssertThat(save.Calls).IsEqual(1);
        AssertThat(closed).IsEqual(1);
        AssertThat(day.Day).IsEqual(2);
    }

    [TestCase]
    public static void NoSaveCommandStillCloses()
    {
        var day = ShopDayTest.NewDay(500);
        var closed = 0;
        day.Closed += _ => closed++;

        day.OpenShop();
        day.CloseShop();

        AssertThat(closed).IsEqual(1);
        AssertThat(day.Day).IsEqual(2);
    }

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

    [TestCase]
    public static void MissingKeysLoadDayOne()
    {
        var day = ShopDayTest.NewDay(500);

        day.Load(new NodeSave(), Owner);

        AssertThat(day.Day).IsEqual(1);
        AssertThat(day.Debt).IsEqual(0);
    }

    [TestCase]
    public static void MalformedStateLoadsDayOne()
    {
        var day = ShopDayTest.NewDay(500);
        var save = new NodeSave();
        save.SetOrAddProperty("day", "two");
        save.SetOrAddProperty("debt", "many");

        day.Load(save, Owner);

        AssertThat(day.Day).IsEqual(1);
        AssertThat(day.Debt).IsEqual(0);
    }

    [TestCase]
    public static void OutOfRangeLoadsDayOne()
    {
        var day = ShopDayTest.NewDay(500);
        var save = new NodeSave();
        save.SetOrAddProperty("day", long.MaxValue);
        save.SetOrAddProperty("debt", long.MaxValue);

        day.Load(save, Owner);

        AssertThat(day.Day).IsEqual(1);
        AssertThat(day.Debt).IsEqual(0);
    }

    [TestCase]
    public static void NegativeDayClampsToOne()
    {
        var day = ShopDayTest.NewDay(500);
        var save = new NodeSave();
        save.SetOrAddProperty("day", -5L);
        save.SetOrAddProperty("debt", 0L);

        day.Load(save, Owner);

        AssertThat(day.Day).IsEqual(1);
    }

    [TestCase]
    public static void NegativeDebtClampsToZero()
    {
        var day = ShopDayTest.NewDay(500);
        var save = new NodeSave();
        save.SetOrAddProperty("day", 4L);
        save.SetOrAddProperty("debt", -3L);

        day.Load(save, Owner);

        AssertThat(day.Day).IsEqual(4);
        AssertThat(day.Debt).IsEqual(0);
    }

    // Records each day-close save and runs the given check inside the save, as the slot writer would.
    private sealed class FakeSaveGame(Func<bool> onSave) : ISaveGameCommand
    {
        public int Calls { get; private set; }

        public bool ManualSave()
        {
            Calls++;
            return onSave();
        }
    }
}
