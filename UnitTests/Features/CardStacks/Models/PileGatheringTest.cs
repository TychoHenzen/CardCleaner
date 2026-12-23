using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Tests.Features.CardStacks.Models;

/// <summary>
///     Which loose cards a gathering pass takes: more than a hundred lying together become one pile, a card at rest on
///     a pile joins it, and two piles that run into each other become one.
/// </summary>
[TestSuite]
public class PileGatheringTest
{
    private const float Link = 0.5f;

    // The cards lie on a grid this far apart, well inside the link distance.
    private static List<Vector3> Grid(int count) =>
        Enumerable.Range(0, count).Select(i => new Vector3(i % 11 * 0.1f, 0.0025f, i / 11 * 0.1f)).ToList();

    [TestCase]
    public static void APassIsDueEveryPeriodAndCountsFromThere()
    {
        var since = 0.0;

        AssertBool(PileGathering.Due(ref since, 0.3, 0.5)).IsFalse();
        AssertBool(PileGathering.Due(ref since, 0.3, 0.5)).IsTrue();
        AssertThat(since).IsEqual(0.0);
    }

    [TestCase]
    public static void ACardIsLooseOnlyAtRestAndFree()
    {
        AssertBool(PileGathering.IsLoose(true, true)).IsTrue();
        AssertBool(PileGathering.IsLoose(false, true)).IsFalse();
        AssertBool(PileGathering.IsLoose(true, false)).IsFalse();
    }

    [TestCase]
    public static void OnlyALyingPileInScopeGathers()
    {
        AssertBool(PileGathering.Gathers(CardBundleKind.Pile, true, false, true)).IsTrue();
        AssertBool(PileGathering.Gathers(CardBundleKind.Deck, true, false, true)).IsFalse();
        AssertBool(PileGathering.Gathers(CardBundleKind.Pile, false, false, true)).IsFalse();
        AssertBool(PileGathering.Gathers(CardBundleKind.Pile, true, true, true)).IsFalse();
        AssertBool(PileGathering.Gathers(CardBundleKind.Pile, true, false, false)).IsFalse();
    }

    [TestCase]
    public static void MoreThanAHundredCardsLyingTogetherFormOnePileAtTheirMiddle()
    {
        var points = Grid(CardBundleRules.MostLooseCards + 1);

        var pile = PileGathering.Forming(points, Link).Single();

        AssertThat(pile.Cards.ToArray()).IsEqual(Enumerable.Range(0, points.Count).ToArray());
        var centre = points.Aggregate(Vector3.Zero, (sum, point) => sum + point) / points.Count;
        AssertThat(pile.At.X).IsEqualApprox(centre.X, 0.0001f);
        AssertThat(pile.At.Z).IsEqualApprox(centre.Z, 0.0001f);
        AssertThat(pile.At.Y).IsBetween(0f, 0.01f);
    }

    [TestCase]
    public static void AHundredCardsStayLoose()
    {
        AssertThat(PileGathering.Forming(Grid(CardBundleRules.MostLooseCards), Link).Count).IsEqual(0);
    }

    [TestCase]
    public static void ACardOnOrBesideAPileJoinsTheNearestAndOneFarAwayStaysLoose()
    {
        var piles = new[] { new PileSpot(Vector3.Zero, 101), new PileSpot(new Vector3(1f, 0f, 0f), 101) };
        Vector3[] cards = [new(0.2f, 0.1f, 0f), new(0.8f, 0.1f, 0f), new(5f, 0f, 0f), new(0f, 3f, 0f)];

        AssertThat(PileGathering.Joining(cards, piles, Link)).IsEqual(new int?[] { 0, 1, null, null });
    }

    [TestCase]
    public static void ACardBelowAPileBaseStillLiesOnItWithinATenth()
    {
        var piles = new[] { new PileSpot(Vector3.Zero, 101) };

        AssertThat(PileGathering.Joining([new Vector3(0f, -0.09f, 0f), new Vector3(0f, -0.2f, 0f)], piles, Link))
            .IsEqual(new int?[] { 0, null });
    }

    [TestCase]
    public static void ALaterPilePoursIntoTheEarlierOneAndAFarPileStays()
    {
        var piles = new[]
        {
            new PileSpot(Vector3.Zero, 120),
            new PileSpot(new Vector3(0.3f, 0f, 0f), 110),
            new PileSpot(new Vector3(10f, 0f, 0f), 105)
        };

        AssertThat(PileGathering.Merges(piles).ToArray()).IsEqual(new[] { new PileMerge(0, 1) });
    }

    // The merged pile grows, so it reaches a pile that neither of the two reached before.
    [TestCase]
    public static void APileThatGrewMayReachOneMore()
    {
        var far = 2f * CardBundleRules.PileRadius(100) * 0.75f + 0.05f;
        var piles = new[]
        {
            new PileSpot(Vector3.Zero, 100),
            new PileSpot(new Vector3(far, 0f, 0f), 100),
            new PileSpot(new Vector3(0.01f, 0f, 0f), 900)
        };

        AssertThat(PileGathering.Merges(piles).Select(merge => merge.From).ToArray()).IsEqual(new[] { 2, 1 });
    }
}
