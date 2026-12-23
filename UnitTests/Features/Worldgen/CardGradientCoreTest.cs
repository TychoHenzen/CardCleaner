using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen;

/// <summary>
/// The signature a card's gradient gives a map place (#727). Every place starts from a point near the card, never
/// from a blank signature: the sampler used to give up and return eight zeros in 73 percent of its calls.
/// </summary>
[TestSuite]
public class CardGradientCoreTest
{
    private const float OneCardRadius = 0.1f;

    // A float distance carries rounding error, and the bound is a radius, not a hairline.
    private const float Tolerance = 1e-4f;

    private static readonly CardSignature Desert = new(new[] { 0.3f, 0.7f, 0.3f, 0.4f, 0f, -0.2f, -0.2f, 0.3f });
    private static readonly CardSignature Tundra = new(new[] { 0.2f, -0.7f, 0.5f, 0.3f, 0f, 0.1f, 0f, -0.1f });

    [TestCase]
    public static void NoPlaceOfAOneCardMapIsBlankOrFartherFromTheCardThanTheSamplingRadius()
    {
        // 10,000 places: four seeds of a 50 by 50 map. A place blends four samples, so the blend stays in the ball.
        var places = new List<CardSignature>();
        foreach (var seed in new ulong[] { 1, 4242, 90210, 777777 })
            places.AddRange(SignaturesOf(Desert, seed, new Vector2I(50, 50)));

        AssertThat(places.Count).IsEqual(10000);
        AssertThat(places.Count(IsAllZero)).IsEqual(0);
        AssertThat(places.Max(place => place.DistanceTo(Desert))).IsLess(OneCardRadius + Tolerance);
    }

    [TestCase]
    public static void EverySampleOfAOneCardMapIsAPointNearTheCard()
    {
        // A 15 by 15 map reads the 16 by 16 sample grid at its own points, so each place is one raw sample, which
        // is where the sampler's give-up showed. 100 seeds give 22,500 samples.
        var samples = HundredSeedSamples.Value;

        AssertThat(samples.Count(IsAllZero)).IsEqual(0);
        AssertThat(samples.Max(sample => sample.DistanceTo(Desert))).IsLess(OneCardRadius + Tolerance);
    }

    [TestCase]
    public static void TheSamplesFillTheBallAroundTheCardInsteadOfSittingOnItsEdgeOrItsCentre()
    {
        var samples = HundredSeedSamples.Value;

        var distances = samples.Select(sample => sample.DistanceTo(Desert)).ToList();

        // In eight dimensions most of a ball's volume lies near its edge (the median distance is 0.917 of the
        // radius), so the spread is wide but not flat.
        AssertThat(distances.Max()).IsGreater(0.95f * OneCardRadius);
        AssertThat(distances.Min()).IsLess(0.5f * OneCardRadius);
        AssertThat(distances.Average()).IsBetween(0.8f * OneCardRadius, 0.95f * OneCardRadius);
    }

    [TestCase]
    public static void ACardNearTheEdgeOfTheSignatureRangeStaysInsideTheRange()
    {
        var corner = new CardSignature(new[] { 1f, -1f, 1f, -1f, 1f, -1f, 1f, -1f });

        var places = SignaturesOf(corner, 4242, new Vector2I(15, 15));

        AssertThat(places.All(place => place.Elements.All(element => element is >= -1f and <= 1f))).IsTrue();
        AssertThat(places.Count(IsAllZero)).IsEqual(0);
    }

    [TestCase]
    public static void ASeedAndCardsGiveTheSameSignaturesEveryTime()
    {
        var cards = new[] { Desert, Tundra };

        var first = SignaturesOf(cards, 4242, new Vector2I(20, 20));
        var again = SignaturesOf(cards, 4242, new Vector2I(20, 20));
        var other = SignaturesOf(cards, 4243, new Vector2I(20, 20));

        AssertThat(again.Select(place => place.Elements.Sum()).ToList())
            .IsEqual(first.Select(place => place.Elements.Sum()).ToList());
        AssertThat(other.Select(place => place.Elements.Sum()).ToList())
            .IsNotEqual(first.Select(place => place.Elements.Sum()).ToList());
    }

    [TestCase]
    public static void TwoCardsSampleAroundTheLineBetweenThemAtTheirMultiCardBonus()
    {
        // The place at the map's corner has no earlier neighbour to vary against, so it is the raw sample times the
        // two-card intensity bonus (1.3). The raw sample lies within 0.8 of the one-card radius, doubled for two
        // cards, of a point on the line between the cards.
        const float rawRadius = 0.1f * 2 * 0.8f;
        const float bonus = 1f + CardGradientCore.MultiCardIntensityBonus;
        var farthest = 0f;

        for (ulong seed = 1; seed <= 60; seed++)
        {
            var corner = CornerOf(new[] { Desert, Tundra }, seed);
            farthest = Max(farthest, DistanceToSegment(corner, Scale(Desert, bonus), Scale(Tundra, bonus)));
        }

        AssertThat(farthest).IsLess(rawRadius * bonus + Tolerance);
        AssertThat(farthest).IsGreater(0.5f * rawRadius * bonus);
    }

    [TestCase]
    public static void ThreeEqualCardsSampleAroundThemAtTheirMultiCardBonus()
    {
        // Three cards sample a Bezier curve through them, which is one point when the cards are equal. The corner
        // place is the raw sample, within 0.6 of the three-card radius of that point, times the intensity bonus (1.6).
        const float rawRadius = 0.1f * 3 * 0.6f;
        const float bonus = 1f + 2 * CardGradientCore.MultiCardIntensityBonus;
        var farthest = 0f;

        for (ulong seed = 1; seed <= 60; seed++)
        {
            var corner = CornerOf(new[] { Desert, Desert, Desert }, seed);
            farthest = Max(farthest, corner.DistanceTo(Scale(Desert, bonus)));
        }

        AssertThat(farthest).IsLess(rawRadius * bonus + Tolerance);
        AssertThat(farthest).IsGreater(0.5f * rawRadius * bonus);
    }

    // Two cases read the raw samples of the same hundred one-card maps, so they are drawn once for the suite. Each
    // seed is a map of its own, so they are built side by side.
    private static readonly Lazy<CardSignature[]> HundredSeedSamples = new(() =>
        Enumerable.Range(1, 100).AsParallel().AsOrdered()
            .SelectMany(seed => SignaturesOf(Desert, (ulong)seed, new Vector2I(15, 15)))
            .ToArray());

    private static List<CardSignature> SignaturesOf(CardSignature card, ulong seed, Vector2I mapSize) =>
        SignaturesOf(new[] { card }, seed, mapSize);

    // Reads every place of a map of this size from the gradient a map builder gets for these cards.
    private static List<CardSignature> SignaturesOf(CardSignature[] cards, ulong seed, Vector2I mapSize)
    {
        var gradient = Gradients.FromCards(cards, RandomSources.Create(seed));
        var places = new List<CardSignature>();
        for (var y = 0; y < mapSize.Y; y++)
        for (var x = 0; x < mapSize.X; x++)
            places.Add(gradient.GetSignatureAt(new Vector2I(x, y), mapSize));
        return places;
    }

    // The place at the map's corner reads the first sample of the grid, with no earlier neighbour to vary against.
    private static CardSignature CornerOf(CardSignature[] cards, ulong seed) =>
        Gradients.FromCards(cards, RandomSources.Create(seed)).GetSignatureAt(new Vector2I(0, 0), new Vector2I(15, 15));

    private static bool IsAllZero(CardSignature signature) => signature.Elements.All(element => element == 0f);

    private static CardSignature Scale(CardSignature signature, float factor) =>
        new(signature.Elements.Select(element => element * factor).ToArray());

    private static float Max(float a, float b) => a > b ? a : b;

    private static float DistanceToSegment(CardSignature point, CardSignature start, CardSignature end)
    {
        var line = end.Elements.Zip(start.Elements, (to, from) => to - from).ToArray();
        var offset = point.Elements.Zip(start.Elements, (at, from) => at - from).ToArray();
        var lengthSquared = line.Sum(part => part * part);
        var along = lengthSquared > 0f
            ? System.Math.Clamp(line.Zip(offset, (a, b) => a * b).Sum() / lengthSquared, 0f, 1f)
            : 0f;
        return (float)System.Math.Sqrt(
            line.Zip(offset, (a, b) => b - a * along).Sum(part => part * part));
    }
}
