namespace CardCleaner.Scripts.Features.Shop.Progression;

/// <summary>What the shop level bar shows for the shop's progression.</summary>
public static class LevelBarSheet
{
    /// <summary>The bar's range, from empty to full.</summary>
    public const double BarMax = 1;

    /// <summary>The label text: the level, marked at the top level, or a dash with no progression.</summary>
    public static string LevelText(IShopProgression? progression) => progression switch
    {
        null => "Level -",
        { AtMaxLevel: true } => $"Level {progression.Level} (max)",
        _ => $"Level {progression.Level}"
    };

    /// <summary>How full the bar is: the share of the current level earned, or empty with no progression.</summary>
    public static double Fill(IShopProgression? progression) => progression?.Progress ?? 0;
}
