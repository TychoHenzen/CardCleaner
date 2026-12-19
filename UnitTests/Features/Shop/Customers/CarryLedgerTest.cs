using System.Linq;
using CardCleaner.Scripts.Features.Shop.Customers;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class CarryLedgerTest
{
    [TestCase]
    public static void ItemsAndOffersComeBackInTheOrderTheyWereTaken()
    {
        var ledger = new CarryLedger<string>();

        ledger.Add("first", new ShelfOffer("a", 4, 4));
        ledger.Add("second", new ShelfOffer("b", 6, 5));

        AssertThat(ledger.Count).IsEqual(2);
        AssertThat(ledger.Items()).ContainsExactly("first", "second");
        AssertThat(ledger.Offers().Select(offer => offer.OfferId)).ContainsExactly("a", "b");
    }

    [TestCase]
    public static void ClearingEmptiesTheLedger()
    {
        var ledger = new CarryLedger<string>();
        ledger.Add("first", new ShelfOffer("a", 4, 4));

        ledger.Clear();

        AssertThat(ledger.Count).IsEqual(0);
        AssertThat(ledger.Offers().Count).IsEqual(0);
    }
}
