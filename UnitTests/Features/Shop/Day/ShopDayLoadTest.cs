using System;
using System.Numerics;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

/// <summary>
///     Loading a saved shop day. A save with neither a day nor a debt is an older save and loads as day 1 with no
///     debt. A day or debt that cannot be read, one entry without the other, or a number beyond the int range fails
///     the load and changes nothing, so the slot keeps its entries (#726). A day below 1 or a debt below 0 is clamped.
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

    // A whole day below 1 or debt below 0 is raised to the minimum; anything inside the int range loads as saved.
    [TestCase(-5L, 0L)]
    [TestCase(4L, -3L)]
    [TestCase(2_147_483_647L, 2_147_483_647L)]
    public static void AWholeDayAndDebtLoadAsSavedOrRaisedToTheirMinimum(long saved, long debt)
    {
        var day = ShopDayTest.NewDay(500);

        day.Load(SaveOf(saved, debt), Owner);

        AssertThat(day.Day).IsEqual((int)Math.Max(1, saved));
        AssertThat(day.Debt).IsEqual((int)Math.Max(0, debt));
    }

    // The slot keeps what it holds, so none of these may load: text, an empty value, a fraction, or a flag in either
    // entry, a null, and a whole number beyond the int range (clamping it would leave a debt of two billion).
    [TestCase("two", 40L)]
    [TestCase("", 40L)]
    [TestCase("5", 40L)]
    [TestCase(3.5, 40L)]
    [TestCase(true, 40L)]
    [TestCase(null, 40L)]
    [TestCase(5L, "many")]
    [TestCase(5L, "")]
    [TestCase(5L, "40")]
    [TestCase(5L, 3.5)]
    [TestCase(5L, true)]
    [TestCase(5L, null)]
    [TestCase(3_000_000_000L, 0L)]
    [TestCase(-3_000_000_000L, 0L)]
    [TestCase(5L, 3_000_000_000L)]
    [TestCase(5L, -3_000_000_000L)]
    [TestCase(long.MaxValue, long.MaxValue)]
    public static void AnUnreadableDayOrDebtFailsTheLoadAndKeepsTheDay(object? saved, object? debt) =>
        AssertTheLoadFails(SaveOf(saved, debt));

    [TestCase]
    public static void AWholeNumberBeyondALongFailsTheLoad() =>
        AssertTheLoadFails(SaveOf(BigInteger.Pow(10, 30), 0L));

    // The game writes the day and the debt together, so one without the other is a damaged save, not an older one.
    [TestCase("day")]
    [TestCase("debt")]
    public static void OneEntryWithoutTheOtherFailsTheLoadAndKeepsTheDay(string only)
    {
        var save = new NodeSave();
        save.SetOrAddProperty(only, 5L);

        AssertTheLoadFails(save);
    }

    private static void AssertTheLoadFails(NodeSave save)
    {
        var day = ShopDayTest.NewDay(500);
        day.Restore(7, 12);

        AssertThrown(() => day.Load(save, Owner)).IsInstanceOf<FormatException>();

        AssertThat(day.Day).IsEqual(7);
        AssertThat(day.Debt).IsEqual(12);
    }

    private static NodeSave SaveOf(object? day, object? debt)
    {
        var save = new NodeSave();
        save.SetOrAddProperty("day", day);
        save.SetOrAddProperty("debt", debt);
        return save;
    }
}
