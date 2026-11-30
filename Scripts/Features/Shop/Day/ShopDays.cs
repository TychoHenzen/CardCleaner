namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>Builds shop days, so a node holds an <see cref="IShopDay" /> and never names the class behind it.</summary>
public static class ShopDays
{
    public static IShopDay Create(float openingMinutes, float closingMinutes, float dayLengthSeconds) =>
        new ShopDay(openingMinutes, closingMinutes, dayLengthSeconds);
}
