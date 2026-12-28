using System;
using System.Globalization;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Scripts.Features.SaveSlots.Models;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>The rows of the slot list.</summary>
[TestSuite]
public class SaveSlotRowsTest
{
    [TestCase]
    public void ARowNamesTheSlotItsSaveTimeAndWhetherItCanBeRead()
    {
        var saved = new DateTime(2026, 3, 4, 5, 6, 0, DateTimeKind.Utc);
        var local = saved.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        var rows = SaveSlotRows.For([
            new SaveSlotInfo(new SaveSlotName("A"), saved, true),
            new SaveSlotInfo(new SaveSlotName("B"), null, false)
        ]);

        AssertThat($"{rows[0].Name} {rows[1].Name}").IsEqual("Row0 Row1");
        AssertThat(rows[0].Text).IsEqual($"A  {local}");
        AssertThat(rows[1].Text).IsEqual("B  unknown  Unreadable");
        AssertBool(rows[0].CanLoad).IsTrue();
        AssertBool(rows[1].CanLoad).IsFalse();
    }
}
