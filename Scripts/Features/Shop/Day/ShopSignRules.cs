namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>What the shop sign shows for the day's state, and what a click on it does.</summary>
public static class ShopSignRules
{
    /// <summary>The open face while the shop is open; the closed face otherwise, and with no day.</summary>
    public static ShopSignFace Face(IShopDayService? day) =>
        day is { IsOpen: true } ? ShopSignFace.Open : ShopSignFace.Closed;

    /// <summary>Opens a closed shop, and closes an open one, which settles the day's bills.</summary>
    public static void Toggle(IShopDayService day)
    {
        if (day.IsOpen)
        {
            day.CloseShop();
            return;
        }

        day.OpenShop();
    }
}
