using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>Which of a figure's looks it wears, as numbers: the draw, the range and the start.</summary>
internal static class FigureWardrobe
{
    /// <summary>A look drawn from <paramref name="random" />; null, with nothing drawn, when there are no looks.</summary>
    public static int? Pick(IRandom random, int lookCount) =>
        lookCount > 0 ? random.RandiRange(0, lookCount - 1) : null;

    /// <summary>True when <paramref name="index" /> names one of <paramref name="lookCount" /> looks.</summary>
    public static bool Has(int index, int lookCount) => index >= 0 && index < lookCount;

    /// <summary>True when a figure that was given <paramref name="look" /> and wears none yet puts it on.</summary>
    public static bool WearsOnReady(int look, int worn) => look >= 0 && worn < 0;
}
