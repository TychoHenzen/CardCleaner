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

    // A day or debt that is there but cannot be read fails the load, so the slot is not written over it (#726).
    [TestCase("two")]
    [TestCase("")]
    [TestCase("5")]
    [TestCase(3.5)]
    [TestCase(true)]
    public static void ADayThatIsNoWholeNumberFailsTheLoadAndKeepsTheDay(object value)
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);
        var save = SaveOf(value, 40L);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    [TestCase("many")]
    [TestCase("")]
    [TestCase("40")]
    [TestCase(3.5)]
    [TestCase(true)]
    public static void ADebtThatIsNoWholeNumberFailsTheLoadAndKeepsTheDay(object value)
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);
        var save = SaveOf(5L, value);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    [TestCase]
    public static void ANullDayOrDebtFailsTheLoad()
    {
        var day = ShopDayTest.NewDay(500);
        var nullDay = new NodeSave();
        nullDay.SetOrAddProperty<string?>("day", null);
        nullDay.SetOrAddProperty("debt", 0L);
        var nullDebt = new NodeSave();
        nullDebt.SetOrAddProperty("day", 5L);
        nullDebt.SetOrAddProperty<string?>("debt", null);

        AssertThrown(() => day.Load(nullDay, Owner)).IsInstanceOf<FormatException>();
        AssertThrown(() => day.Load(nullDebt, Owner)).IsInstanceOf<FormatException>();
    }

    // The game writes the day and the debt together, so one without the other is a damaged save, not an older one.
    [TestCase]
    public static void ADayWithNoDebtFailsTheLoadAndKeepsTheDay()
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);
        var save = new NodeSave();
        save.SetOrAddProperty("day", 5L);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    [TestCase]
    public static void ADebtWithNoDayFailsTheLoadAndKeepsTheDay()
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);
        var save = new NodeSave();
        save.SetOrAddProperty("debt", 40L);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    // Clamping a number beyond the int range would leave a debt of two billion, so it fails the load instead.
    [TestCase(3_000_000_000L, 0L)]
    [TestCase(-3_000_000_000L, 0L)]
    [TestCase(5L, 3_000_000_000L)]
    [TestCase(5L, -3_000_000_000L)]
    [TestCase(long.MaxValue, long.MaxValue)]
    public static void AWholeNumberBeyondTheIntRangeFailsTheLoadAndKeepsTheDay(long saved, long debt)
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);
        var save = SaveOf(saved, debt);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    [TestCase]
    public static void AWholeNumberBeyondALongFailsTheLoad()
    {
        var day = ShopDayTest.NewDay(500);
        var save = SaveOf(System.Numerics.BigInteger.Pow(10, 30), 0L);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void TheLargestWholeDayAndDebtStillLoad()
    {
        var day = ShopDayTest.NewDay(500);

        day.Load(SaveOf((long)int.MaxValue, (long)int.MaxValue), Owner);

        AssertThat(day.Day).IsEqual(int.MaxValue);
        AssertThat(day.Debt).IsEqual(int.MaxValue);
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

    private static NodeSave SaveOf(object day, object debt)
    {
        var save = new NodeSave();
        save.SetOrAddProperty("day", day);
        save.SetOrAddProperty("debt", debt);
        return save;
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
