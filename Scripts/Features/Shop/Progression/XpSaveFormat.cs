using System;
using System.Numerics;

namespace CardCleaner.Scripts.Features.Shop.Progression;

/// <summary>How the XP total is written into a slot and read back.</summary>
public static class XpSaveFormat
{
    /// <summary>The key of the XP entry in the node's save.</summary>
    public const string Key = "xp";

    /// <summary>Keeps XP plus one checkout's gain inside int.MaxValue, so the total never overflows.</summary>
    public const int MaxXp = int.MaxValue / 2;

    /// <summary>
    ///     The XP a save holds. A save with no entry (an older save) is 0, and a whole number outside the allowed
    ///     range is clamped into it. An entry that is there but is not a whole number throws
    ///     <see cref="FormatException" />, so the load fails and the slot keeps the entry.
    /// </summary>
    public static int Read(bool found, object? raw)
    {
        if (!found)
            return 0;

        BigInteger? whole = raw switch
        {
            long value => value,
            int value => value,
            BigInteger value => value,
            _ => null,
        };
        // The failed load logs nothing but the exception message, so it names the entry and what it held.
        if (whole is not { } number)
            throw new FormatException($"Shop XP save is unreadable: xp is not a whole number ({raw ?? "null"})");

        return (int)BigInteger.Clamp(number, 0, MaxXp);
    }
}
