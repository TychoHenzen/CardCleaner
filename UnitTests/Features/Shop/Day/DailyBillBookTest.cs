using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class DailyBillBookTest
{
    private const int RentAmount = 40;
    private const int WageAmount = 25;

    [TestCase]
    public static void LinesFollowConstructorOrderAndTotalSums()
    {
        var book = new DailyBillBook(new IDailyBillSource[]
        {
            new FakeSource(new BillLine("Rent", RentAmount)),
            new FakeSource(new BillLine("Wage", WageAmount)),
        });

        var names = book.LinesFor(1).Select(line => line.Name).ToArray();

        AssertThat(string.Join(",", names)).IsEqual("Rent,Wage");
        AssertThat(book.TotalFor(1)).IsEqual(RentAmount + WageAmount);
    }

    [TestCase]
    public static void EmptySourceContributesNothing()
    {
        var book = new DailyBillBook(new IDailyBillSource[] { new FakeSource() });

        AssertThat(book.LinesFor(1).Count).IsEqual(0);
        AssertThat(book.TotalFor(1)).IsEqual(0);
    }

    [TestCase]
    public static void NonPositiveLinesAreDropped()
    {
        var book = new DailyBillBook(new IDailyBillSource[]
        {
            new FakeSource(
                new BillLine("Rent", RentAmount),
                new BillLine("Zero", 0),
                new BillLine("Credit", -5)),
        });

        var names = book.LinesFor(1).Select(line => line.Name).ToArray();

        AssertThat(string.Join(",", names)).IsEqual("Rent");
        AssertThat(book.TotalFor(1)).IsEqual(RentAmount);
    }

    [TestCase]
    public static void PassesTheDayToEachSource()
    {
        var source = new FakeSource(new BillLine("Rent", RentAmount));
        var book = new DailyBillBook(new IDailyBillSource[] { source });

        book.LinesFor(3);

        AssertThat(source.Days.Count).IsEqual(1);
        AssertThat(source.Days[0]).IsEqual(3);
    }

    private sealed class FakeSource(params BillLine[] lines) : IDailyBillSource
    {
        public List<int> Days { get; } = new();

        public IEnumerable<BillLine> GetBillLines(int day)
        {
            Days.Add(day);
            return lines;
        }
    }
}
