namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The corner HUD's lines as the player reads them: the balance, the day number and the clock face. A figure that
///     is not known yet reads as a dash, so the HUD shows its layout before its services arrive.
/// </summary>
public static class ShopHudSheet
{
    public static string Money(int? balance) => balance is { } value ? $"Money: {value}" : "Money: -";

    public static string Day(int? day) => day is { } value ? $"Day {value}" : "Day -";

    /// <summary>The clock face as hours and minutes, from the minutes since midnight.</summary>
    public static string Time(int? minutesOfDay) =>
        minutesOfDay is { } minutes ? $"{minutes / 60:D2}:{minutes % 60:D2}" : "--:--";
}
