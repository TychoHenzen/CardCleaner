using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     What a <see cref="CustomerSpawner" /> decides with no node: how many customers a day brings, how many it has
///     spawned since the shop opened, the random source it needs, and whether it was injected. The arrival schedule
///     is an <see cref="ArrivalDriver" />, which this class builds and follows the shop day with.
/// </summary>
internal sealed class CustomerSpawning
{
    private readonly Func<string> _owner;
    private readonly Func<IRandom?> _random;

    /// <param name="owner">Names the spawner in a message.</param>
    /// <param name="random">The random source, or null while there is none.</param>
    /// <param name="customersPerDay">The customers a day brings, before the expansion lots.</param>
    /// <param name="extraCustomersPerDay">What the owned expansion lots add.</param>
    /// <param name="spawn">Spawns one customer now.</param>
    public CustomerSpawning(
        Func<string> owner,
        Func<IRandom?> random,
        Func<int> customersPerDay,
        Func<int> extraCustomersPerDay,
        Action spawn)
    {
        (_owner, _random) = (owner, random);
        Arrivals = new ArrivalDriver(
            () => RandomSource,
            () => EffectiveCustomersPerDay(customersPerDay(), extraCustomersPerDay()),
            spawn);
        Arrivals.Opened += () => SpawnedCount = 0;
    }

    public ArrivalDriver Arrivals { get; }

    /// <summary>The random source for arrival minutes, wishes and rolls. Throws while there is none.</summary>
    public IRandom RandomSource => _random() ?? throw new InvalidOperationException(
        $"{_owner()} has no random source: inject IRandom or assign Rng");

    /// <summary>Customers spawned since the shop last opened.</summary>
    public int SpawnedCount { get; private set; }

    /// <summary>The customers a day brings: the export plus what the owned lots add. Negative counts as 0.</summary>
    public static int EffectiveCustomersPerDay(int customersPerDay, int extraCustomersPerDay) =>
        Math.Max(0, customersPerDay) + Math.Max(0, extraCustomersPerDay);

    /// <summary>Counts one spawned customer.</summary>
    public void Spawned() => SpawnedCount++;

    /// <summary>Logs an error when a spawner without a resolver to inject it is missing a service it needs.</summary>
    public void CheckInjected(bool hasResolver, bool hasDay, bool hasComplaints, bool hasHandoff)
    {
        if (!hasResolver && !(hasDay && hasComplaints && hasHandoff))
            ILog.Error($"{_owner()} was not injected");
    }
}
