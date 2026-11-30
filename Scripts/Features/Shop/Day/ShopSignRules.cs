namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     What the shop sign shows and what a click on it does. The board shows the state, not the action: the click
///     prompt under the crosshair says what a click does.
/// </summary>
public static class ShopSignRules
{
    public const string OpenText = "OPEN";
    public const string ClosedText = "CLOSED";

    public static string Board(bool open) => open ? OpenText : ClosedText;

    public static string Prompt(bool open) => open ? "Close the shop" : "Open the shop";

    /// <summary>Opens a closed shop, and closes an open one, which settles the day's bills.</summary>
    public static void Toggle(IShopDayService day)
    {
        if (day.IsOpen)
            day.CloseShop();
        else
            day.OpenShop();
    }
}
