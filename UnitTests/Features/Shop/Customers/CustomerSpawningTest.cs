using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.Day;
using NSubstitute;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class CustomerSpawningTest
{
    private static CustomerSpawning Spawning(Func<IRandom?>? random = null) =>
        new(() => "Spawner", random ?? (() => null), () => 6, () => 0, () => { });

    [TestCase(6, 0, 6)]
    [TestCase(6, 3, 9)]
    [TestCase(-2, 3, 3)]
    [TestCase(6, -4, 6)]
    public static void TheDayBringsTheExportPlusWhatTheLotsAddNeverBelowZero(int export, int extra, int expected)
    {
        AssertThat(CustomerSpawning.EffectiveCustomersPerDay(export, extra)).IsEqual(expected);
    }

    [TestCase]
    public static void WithNoRandomSourceTheSpawnerIsNamedInTheError()
    {
        var spawning = Spawning();

        var thrown = AssertThrown(() => _ = spawning.RandomSource);

        thrown.IsInstanceOf<InvalidOperationException>().HasMessage(
            "Spawner has no random source: inject IRandom or assign Rng");
    }

    [TestCase]
    public static void ARandomSourceIsReadWhenAsked()
    {
        var rng = new Pcg32Random(1UL);

        AssertBool(ReferenceEquals(Spawning(() => rng).RandomSource, rng)).IsTrue();
    }

    [TestCase]
    public static void TheSpawnCountStartsOverWhenTheShopOpens()
    {
        var spawning = Spawning(() => new Pcg32Random(1UL));
        var day = Substitute.For<IShopDayService>();
        day.OpeningMinute.Returns(480);
        day.ClosingMinute.Returns(1080);
        spawning.Arrivals.Follow(day);
        spawning.Spawned();
        spawning.Spawned();

        AssertThat(spawning.SpawnedCount).IsEqual(2);
        day.Opened += Raise.Event<Action>();

        AssertThat(spawning.SpawnedCount).IsEqual(0);
    }
}
