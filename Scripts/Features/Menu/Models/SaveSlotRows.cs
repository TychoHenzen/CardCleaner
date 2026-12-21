using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CardCleaner.Scripts.Features.SaveSlots.Models;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>One row of the slot list: its node name, its text and whether its Load button works.</summary>
public sealed record SaveSlotRow(string Name, string Text, bool CanLoad, SaveSlotInfo Slot);

/// <summary>
///     The slot list's rows of name and saved time. A slot that cannot be read is tagged Unreadable and cannot be
///     loaded; it can still be deleted.
/// </summary>
public static class SaveSlotRows
{
    public static IReadOnlyList<SaveSlotRow> For(IReadOnlyList<SaveSlotInfo> slots) =>
        slots.Select((info, index) => new SaveSlotRow($"Row{index}", Describe(info), info.IsReadable, info)).ToList();

    private static string Describe(SaveSlotInfo info)
    {
        var saved = info.SavedAtUtc is { } utc
            ? utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : "unknown";
        var tag = info.IsReadable ? string.Empty : "  Unreadable";
        return $"{info.Name.Value}  {saved}{tag}";
    }
}
