using System;
using CardCleaner.Scripts.Core.Interfaces;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     How the shop day is written into and read back from a <see cref="NodeSave" />: the day number and the
///     carried debt. The game always writes the two together, so a save with neither is an older save and reads as
///     day 1 with no debt. A save with only one of them, or with one that is not a whole number or lies beyond the
///     int range, is damaged: <see cref="Read" /> throws a <see cref="FormatException" /> so the load fails and the
///     slot keeps what it holds. A whole day below 1 or debt below 0 is clamped, with a warning.
/// </summary>
public static class DaySaveFormat
{
    private const string DayKey = "day";
    private const string DebtKey = "debt";

    public static void Write(NodeSave save, int day, int debt)
    {
        save.SetOrAddProperty(DayKey, day);
        save.SetOrAddProperty(DebtKey, debt);
    }

    /// <param name="save">The saved node.</param>
    /// <param name="owner">The saving node's name, used in log messages.</param>
    /// <exception cref="FormatException">Only one of the day and the debt is saved, or one is unreadable.</exception>
    public static DayState Read(NodeSave save, string owner)
    {
        var hasDay = save.TryGetProperty<object>(DayKey, out var rawDay);
        var hasDebt = save.TryGetProperty<object>(DebtKey, out var rawDebt);
        if (!hasDay && !hasDebt)
            return new DayState(1, 0);

        var day = hasDay ? AsWhole(rawDay) : null;
        var debt = hasDebt ? AsWhole(rawDebt) : null;
        if (!DayState.TryParse(day, debt, out var state))
        {
            // The failed load logs nothing but the exception message, so it names both entries and what they held.
            throw new FormatException($"{owner}: Shop day save is unreadable: {DayKey} is {Describe(hasDay, rawDay)}, "
                + $"{DebtKey} is {Describe(hasDebt, rawDebt)} (each must be a whole number within the int range).");
        }

        if (state.Day != day || state.Debt != debt)
            ILog.Warning($"{owner}: saved day or debt was out of range and has been clamped to day {state.Day}, "
                + $"debt {state.Debt}.");
        return state;
    }

    // Read as object: a typed read of a corrupt value throws a type error instead of telling the entry apart.
    private static long? AsWhole(object? raw) => raw switch
    {
        long whole => whole,
        int whole => whole,
        _ => null,
    };

    private static string Describe(bool present, object? raw) =>
        !present ? "missing" : raw is null ? "null" : $"'{raw}'";
}
