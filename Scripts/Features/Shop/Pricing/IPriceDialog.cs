namespace CardCleaner.Scripts.Features.Shop.Pricing;

/// <summary>What the pricing screen is pricing, and what each press on it does to that stock.</summary>
public interface IPriceDialog
{
    /// <summary>True from an open until the matching close.</summary>
    bool IsOpen { get; }

    /// <summary>The stock being priced, or null while closed.</summary>
    IPricedStock? Stock { get; }

    /// <summary>
    ///     Starts pricing <paramref name="stock" />, or switches to it when already open. Returns true when the
    ///     dialog was closed before, so the screen has to claim the cursor. <paramref name="entry" /> is the stock's
    ///     price, kept inside the allowed range, for the entry to start at.
    /// </summary>
    bool Open(IPricedStock stock, out int entry);

    /// <summary>Stops pricing. False, and no change, when it was not open.</summary>
    bool Close();

    /// <summary>True when the close action was pressed while the dialog is open.</summary>
    bool ClosesOn(bool closeActionPressed);

    /// <summary>The figures under the entry for the price typed in it: market price, cost, profit, buyers.</summary>
    string Figures(long entry);

    /// <summary>The price the Market price button puts in the entry: the stock's, or the entry as it is.</summary>
    double MarketEntry(double current);

    /// <summary>Sets the stock's price to the entry, kept inside the allowed range.</summary>
    void Apply(long entry);
}
