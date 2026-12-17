using System;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Day;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopDaySaveTest
{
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

    // The format stays as it was: two whole-number entries, "day" and "debt", and nothing else (#726).
    [TestCase]
    public static void SaveWritesOnlyTheDayAndTheDebtAsWholeNumbers()
    {
        var day = ShopDayTest.NewDay(10);
        day.Restore(7, 12);
        var save = new NodeSave();

        day.Save(save);

        AssertThat(save.Properties.Count).IsEqual(2);
        AssertThat(save.Properties["day"]).IsEqual(7);
        AssertThat(save.Properties["debt"]).IsEqual(12);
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
