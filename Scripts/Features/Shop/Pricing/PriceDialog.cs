namespace CardCleaner.Scripts.Features.Shop.Pricing;

internal sealed class PriceDialog : IPriceDialog
{
    public bool IsOpen { get; private set; }

    public IPricedStock? Stock { get; private set; }

    public bool Open(IPricedStock stock, out int entry)
    {
        Stock = stock;
        entry = ShopPrice.Clamp(stock.Price);
        var wasClosed = !IsOpen;
        IsOpen = true;
        return wasClosed;
    }

    public bool Close()
    {
        if (!IsOpen)
            return false;

        IsOpen = false;
        Stock = null;
        return true;
    }

    public bool ClosesOn(bool closeActionPressed) => IsOpen && closeActionPressed;

    public string Figures(long entry) =>
        Stock == null
            ? string.Empty
            : string.Join("\n", PricingSheet.Lines(Stock.MarketValue, Stock.UnitCost, ShopPrice.Clamp(entry)));

    public double MarketEntry(double current) => Stock?.MarketValue ?? current;

    public void Apply(long entry) => Stock?.SetPrice(ShopPrice.Clamp(entry));
}
