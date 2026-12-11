using System.Linq;
using CardCleaner.Scripts.Features.Hand.Models;

namespace CardCleaner.Tests.Features.Hand.Models;

/// <summary>
///     How deep each item of the hand's stack lies: every item lies wholly in front of the item under it, a clear gap
///     away, whatever the thickness of either, and the top item keeps its place however deep the stack grows. A card
///     is drawn 2.5 mm behind its middle and 6.2 mm ahead of it (its text), a booster pack 46.2 mm above its base.
/// </summary>
[TestSuite]
public class HandStackDepthTest
{
    private const float Gap = 0.002f;
    private const float Tolerance = 1e-5f;
    private static readonly HeldSlab Card = new(0.0025f, 0.0062f);
    private static readonly HeldSlab Booster = new(0f, 0.0462f);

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
    public static void TenCardsEachLieTheirReachAndTheGapInFrontOfTheOneUnderIt()
    {
        var stack = Enumerable.Repeat(Card, 10).ToArray();

        var depths = HandStackDepth.Of(stack, Gap);

        var step = Card.Ahead + Gap + Card.Behind;
        for (var i = 1; i < depths.Length; i++)
            AssertThat(depths[i] - depths[i - 1]).IsBetween(step - Tolerance, step + Tolerance);
    }

    // However many booster packs the hand holds, the top one lies at 0, where a single item would, and the ones under
    // it lie further back, so the stack never grows toward the camera.
    [TestCase]
    public static void TheTopItemLiesAtZeroAndEveryItemUnderItLiesBehindIt()
    {
        foreach (var count in new[] { 1, 2, 30, 100 })
        {
            var stack = Enumerable.Repeat(Booster, count).ToArray();

            var depths = HandStackDepth.Of(stack, Gap);

            AssertThat(depths[^1]).IsEqual(0f);
            AssertBool(depths.SkipLast(1).All(depth => depth < 0f)).IsTrue();
            AssertEachClearsTheOneUnderIt(stack, depths);
        }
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
