using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The Bills app's page as the player reads it: the day, one row per bill line with its amount, and the total. A
///     day without bills shows a message instead, and no total.
/// </summary>
public static class BillsSheet
{
    public const string EmptyMessage = "No bills today.";

    public static string Title(int day) => $"Day {day}";

    public static IReadOnlyList<(string Name, string Amount)> Rows(IReadOnlyList<BillLine> lines) =>
        lines.Select(line => (line.Name, line.Amount.ToString())).ToList();

    public static string Empty(IReadOnlyList<BillLine> lines) => lines.Count > 0 ? "" : EmptyMessage;

    public static string Total(IReadOnlyList<BillLine> lines, int total) =>
        lines.Count > 0 ? $"Total: {total}" : "";
}
