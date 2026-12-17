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
        var day = Entry.From(save, DayKey);
        var debt = Entry.From(save, DebtKey);
        if (!day.Present && !debt.Present)
            return new DayState(1, 0);

        if (!DayState.TryParse(day.Whole, debt.Whole, out var state))
        {
            // The failed load logs nothing but the exception message, so it names both entries and what they held.
            throw new FormatException($"{owner}: Shop day save is unreadable: {DayKey} is {day}, {DebtKey} is {debt} "
                + "(each must be a whole number within the int range).");
        }

        WarnIfClamped(owner, state, day, debt);
        return state;
    }

    private static void WarnIfClamped(string owner, DayState state, Entry day, Entry debt)
    {
        if (state.Day != day.Whole || state.Debt != debt.Whole)
            ILog.Warning($"{owner}: saved day or debt was out of range and has been clamped to day {state.Day}, "
                + $"debt {state.Debt}.");
    }

    /// <summary>One saved value as it was read: whether the entry is there and what it holds.</summary>
    private readonly record struct Entry(bool Present, object? Raw)
    {
        /// <summary>The value as a whole number, or null when the entry is missing or holds anything else.</summary>
        public long? Whole => Raw switch
        {
            long whole => whole,
            int whole => whole,
            _ => null,
        };

        // Read as object: a typed read of a corrupt value throws a type error instead of telling the entry apart.
        public static Entry From(NodeSave save, string key)
        {
            var present = save.TryGetProperty<object>(key, out var raw);
            return new Entry(present, raw);
        }

        public override string ToString() => !Present ? "missing" : Raw is null ? "null" : $"'{Raw}'";
    }
}
