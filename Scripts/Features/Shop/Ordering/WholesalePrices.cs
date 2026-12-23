using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>Reads the wholesale cost of a product off the rows of an order catalog. No engine types.</summary>
public static class WholesalePrices
{
    /// <summary>The price of the first row with the id, or null when no row has it.</summary>
    public static int? PriceOf(string id, IEnumerable<(string Id, int Price)> rows) =>
        rows.Where(row => row.Id == id).Select(row => (int?)row.Price).FirstOrDefault();
}
