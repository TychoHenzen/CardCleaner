using System;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

/// <summary>
///     Loading a saved shop day. A save with neither a day nor a debt is an older save and loads as day 1 with no
///     debt. A day or debt that is there but cannot be read, one entry without the other, or a number beyond the int
///     range fails the load and changes nothing, so the slot keeps its entries (#726). A day below 1 or a debt below
///     0 is clamped.
/// </summary>
[TestSuite]
public class ShopDayLoadTest
{
    private const string Owner = "ShopDayService";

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
}
