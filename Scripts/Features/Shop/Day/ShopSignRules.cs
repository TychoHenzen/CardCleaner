using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     What the shop sign shows and what a click on it does. The board shows the state, not the action: the click
///     prompt under the crosshair says what a click does.
/// </summary>
public static class ShopSignRules
{
    public const string OpenText = "OPEN";
    public const string ClosedText = "CLOSED";

    /// <summary>The board lights green while the shop is open.</summary>
    public static readonly Color OpenColour = new(0.35f, 0.95f, 0.45f);

    /// <summary>The board lights red while the shop is closed.</summary>
    public static readonly Color ClosedColour = new(1f, 0.38f, 0.32f);

    public static string Board(bool open) => open ? OpenText : ClosedText;

    public static Color Colour(bool open) => open ? OpenColour : ClosedColour;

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
