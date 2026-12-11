using System.Linq;
using CardCleaner.Scripts.Features.Hand.Models;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     How deep each item of the hand's stack lies: every item lies wholly in front of the item under it, a clear gap
///     away, whatever the thickness of either. A card is 5 mm thick about its middle, a booster pack 45 mm thick
///     above its base.
/// </summary>
[TestSuite]
public class HandStackDepthTest
{
    private const float Gap = 0.002f;
    private const float Tolerance = 1e-6f;
    private static readonly HeldSlab Card = new(0.0025f, 0.0025f);
    private static readonly HeldSlab Booster = new(0f, 0.045f);

    // E4: a booster pack and then two cards; neither card lies inside the booster pack's body.
    [TestCase]
    public static void ABoosterPackAndTwoCardsEachLieWhollyInFrontOfTheItemUnderIt()
    {
        HeldSlab[] stack = [Booster, Card, Card];

        AssertEachClearsTheOneUnderIt(stack, HandStackDepth.Of(stack, Gap));
    }

    [TestCase]
    public static void ABoosterPackOnTopOfCardsLiesWhollyInFrontOfThem()
    {
        HeldSlab[] stack = [Card, Card, Booster, Card];

        AssertEachClearsTheOneUnderIt(stack, HandStackDepth.Of(stack, Gap));
    }

    // E5: no two of ten cards lie at the same depth, so no two faces meet.
    [TestCase]
    public static void TenCardsEachLieTheirThicknessAndTheGapInFrontOfTheOneUnderIt()
    {
        var stack = Enumerable.Repeat(Card, 10).ToArray();

        var depths = HandStackDepth.Of(stack, Gap);

        AssertThat(depths[0]).IsEqual(0f);
        for (var i = 1; i < depths.Length; i++)
            AssertThat(depths[i] - depths[i - 1]).IsBetween(0.005f + Gap - Tolerance, 0.005f + Gap + Tolerance);
    }

    [TestCase]
    public static void AnEmptyStackHasNoDepths()
    {
        AssertThat(HandStackDepth.Of([], Gap).Length).IsEqual(0);
    }

    private static void AssertEachClearsTheOneUnderIt(HeldSlab[] stack, float[] depths)
    {
        AssertThat(depths.Length).IsEqual(stack.Length);
        for (var i = 1; i < stack.Length; i++)
        {
            var faceUnder = depths[i - 1] + stack[i - 1].Ahead;
            var back = depths[i] - stack[i].Behind;
            AssertThat(back - faceUnder).IsBetween(Gap - Tolerance, Gap + Tolerance);
        }
    }
}
