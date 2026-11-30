using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class BillsSheetTest
{
    [TestCase]
    public static void ListsEachLineWithItsAmountAndTheTotal()
    {
        BillLine[] lines = [new("Rent", 40), new("Power", 12)];

        var rows = BillsSheet.Rows(lines).Select(row => $"{row.Name}={row.Amount}");

        AssertThat(BillsSheet.Title(1)).IsEqual("Day 1");
        AssertThat(string.Join(",", rows)).IsEqual("Rent=40,Power=12");
        AssertThat(BillsSheet.Empty(lines)).IsEqual("");
        AssertThat(BillsSheet.Total(lines, 52)).IsEqual("Total: 52");
    }

    [TestCase]
    public static void ADayWithoutBillsShowsTheMessageAndNoTotal()
    {
        var lines = Array.Empty<BillLine>();

        AssertThat(BillsSheet.Rows(lines).Count).IsEqual(0);
        AssertThat(BillsSheet.Empty(lines)).IsEqual("No bills today.");
        AssertThat(BillsSheet.Total(lines, 0)).IsEqual("");
    }
}
