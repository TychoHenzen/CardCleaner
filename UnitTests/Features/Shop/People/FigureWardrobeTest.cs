using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Tests.Features.Shop.People;

[TestSuite]
public class FigureWardrobeTest
{
    [TestCase]
    public static void ALookIsDrawnInRangeWhenThereAreLooks()
    {
        var rng = new Pcg32Random(5UL);

        for (var i = 0; i < 50; i++)
            AssertInt(FigureWardrobe.Pick(rng, 3)!.Value).IsBetween(0, 2);
    }

    [TestCase]
    public static void NothingIsDrawnWhenThereAreNoLooks()
    {
        var rng = new Pcg32Random(5UL);
        var same = new Pcg32Random(5UL);

        AssertBool(FigureWardrobe.Pick(rng, 0).HasValue).IsFalse();
        AssertThat(rng.Randi()).IsEqual(same.Randi());
    }

    [TestCase(-1, 3, false)]
    [TestCase(0, 3, true)]
    [TestCase(2, 3, true)]
    [TestCase(3, 3, false)]
    [TestCase(0, 0, false)]
    public static void ALookIsOneOfTheLooksOnlyWithinTheRange(int index, int count, bool has)
    {
        AssertBool(FigureWardrobe.Has(index, count)).IsEqual(has);
    }

    [TestCase(-1, -1, false)]
    [TestCase(2, -1, true)]
    [TestCase(2, 0, false)]
    [TestCase(-1, 1, false)]
    public static void AFigureWearsItsGivenLookOnReadyOnlyWhileItWearsNone(int look, int worn, bool wears)
    {
        AssertBool(FigureWardrobe.WearsOnReady(look, worn)).IsEqual(wears);
    }
}
