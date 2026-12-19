using System;
using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>How the counter reads the names of its numbered markers (<c>QueueSlot0</c>, <c>ItemSpot1</c>).</summary>
public static class MarkerNames
{
    /// <summary>The number after <paramref name="prefix" />, or -1 when the name does not carry one.</summary>
    public static int IndexAfter(string name, string prefix)
    {
        if (!name.StartsWith(prefix, StringComparison.Ordinal))
            return -1;

        return int.TryParse(name.AsSpan(prefix.Length), out var index) ? index : -1;
    }

    /// <summary>
    ///     The positions in <paramref name="names" /> of the names that carry a number after <paramref name="prefix" />,
    ///     ordered by that number.
    /// </summary>
    public static int[] OrderedPositions(IReadOnlyList<string> names, string prefix) => Enumerable
        .Range(0, names.Count)
        .Select(position => (Position: position, Index: IndexAfter(names[position], prefix)))
        .Where(pair => pair.Index >= 0)
        .OrderBy(pair => pair.Index)
        .Select(pair => pair.Position)
        .ToArray();

    /// <summary>The error to log when a counter has none of a kind of marker, or null when it has some.</summary>
    public static string? MissingMessage(string owner, string prefix, int found) =>
        found == 0 ? $"{owner} has no {prefix} markers; customers cannot queue." : null;
}
