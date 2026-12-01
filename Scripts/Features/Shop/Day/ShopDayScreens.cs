namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Builds the presenters behind the shop day's screen nodes, so each node holds an interface and never names the
///     class behind it.
/// </summary>
public static class ShopDayScreens
{
    public static IShopHudPresenter Hud() => new ShopHudPresenter();

    public static IShopSignPresenter Sign() => new ShopSignPresenter();

    public static IBillsPresenter Bills() => new BillsPresenter();

    public static IDayReportPresenter Report() => new DayReportPresenter();
}
