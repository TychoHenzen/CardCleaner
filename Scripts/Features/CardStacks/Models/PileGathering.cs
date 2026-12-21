using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>A pile as the gathering rules see it: where the middle of its base is and how many cards it holds.</summary>
public readonly record struct PileSpot(Vector3 At, int Count);

/// <summary>A new pile: the cards it is made of (indices into the loose cards) and where its base goes.</summary>
public sealed record NewPile(IReadOnlyList<int> Cards, Vector3 At);

/// <summary>A pile that pours into another (both indices into the piles): <paramref name="From" /> is emptied.</summary>
public readonly record struct PileMerge(int Into, int From);

/// <summary>
///     Which loose cards a pass of the card gathering takes: a loose card at rest on or beside a pile joins the nearest
///     such pile, more than <see cref="CardBundleRules.MostLooseCards" /> loose cards linked to each other become one
///     pile where they lay, and two piles that run into each other become one.
/// </summary>
public static class PileGathering
{
    // A card resting this far below a pile's base or above its top still lies on it.
    private const float JoinBelow = 0.1f;
    private const float JoinAbove = 0.3f;

    // Two piles merge once they overlap by this share of their summed radii.
    private const float MergeShare = 0.75f;

    // A new pile starts a hair above the floor the cards lay on, so it never starts inside it.
    private const float StartLift = 0.005f;

    /// <summary>
    ///     Adds the <paramref name="delta" /> seconds that passed to <paramref name="since" /> and says whether a pass
    ///     is due, every <paramref name="period" /> seconds, which also starts the count again.
    /// </summary>
    public static bool Due(ref double since, double delta, double period)
    {
        since += delta;
        if (since < period)
            return false;

        since = 0;
        return true;
    }

    /// <summary>
    ///     A loose card is one that has come to rest (a card freezes once it lies still) and lies free in the world
    ///     (<see cref="BundleRules.IsFree" />).
    /// </summary>
    public static bool IsLoose(bool atRest, bool free) => atRest && free;

    /// <summary>A pile takes cards and merges only when it is there, carried by nobody and in the gathered scope.</summary>
    public static bool Gathers(CardBundleKind kind, bool alive, bool held, bool inScope) =>
        kind == CardBundleKind.Pile && alive && !held && inScope;

    /// <summary>
    ///     Which pile each of <paramref name="cards" /> joins: the nearest, level, of those it lies on or beside
    ///     within half the <paramref name="link" /> distance of the rim, or null.
    /// </summary>
    public static int?[] Joining(IReadOnlyList<Vector3> cards, IReadOnlyList<PileSpot> piles, float link) =>
        cards.Select(card => NearestUnder(card, piles, link)).ToArray();

    private static int? NearestUnder(Vector3 card, IReadOnlyList<PileSpot> piles, float link) =>
        Enumerable.Range(0, piles.Count)
            .Where(i => LiesOn(card, piles[i], link))
            .OrderBy(i => Flat(card - piles[i].At).Length())
            .Select(i => (int?)i)
            .FirstOrDefault();

    private static bool LiesOn(Vector3 point, PileSpot pile, float link)
    {
        var reach = CardBundleRules.PileRadius(pile.Count) + link / 2f;
        var above = point.Y - pile.At.Y;
        return Flat(point - pile.At).Length() <= reach
               && above >= -JoinBelow && above <= CardBundleRules.PileHeight(pile.Count) + JoinAbove;
    }

    /// <summary>
    ///     The piles that form from loose cards at <paramref name="points" />: each group of more than
    ///     <see cref="CardBundleRules.MostLooseCards" /> cards linked within <paramref name="link" />, its base at the
    ///     middle of the group, a hair above the floor the lowest card lay on.
    /// </summary>
    public static IReadOnlyList<NewPile> Forming(IReadOnlyList<Vector3> points, float link)
    {
        if (points.Count <= CardBundleRules.MostLooseCards)
            return [];

        return CardClusters.LargerThan(points, link, CardBundleRules.MostLooseCards)
            .Select(group => new NewPile(group, BaseOf(group.Select(i => points[i]).ToList())))
            .ToList();
    }

    private static Vector3 BaseOf(IReadOnlyList<Vector3> points)
    {
        var centre = points.Aggregate(Vector3.Zero, (sum, point) => sum + point) / points.Count;
        var floor = points.Min(point => point.Y) - CardBundleRules.CardSize.Y / 2f;
        return new Vector3(centre.X, floor + StartLift, centre.Z);
    }

    /// <summary>
    ///     The pourings, in order, among <paramref name="piles" />: a later pile pours into an earlier one it runs
    ///     into, so the pile that formed first keeps its place and its seed, and the later pile's cards are laid after
    ///     its own, on top. A pile grows as it takes another in, so it may then reach one it did not before.
    /// </summary>
    public static IReadOnlyList<PileMerge> Merges(IReadOnlyList<PileSpot> piles)
    {
        var merges = new List<PileMerge>();
        var left = Enumerable.Range(0, piles.Count).Select(i => (Index: i, Spot: piles[i])).ToList();
        for (var i = 0; i < left.Count; i++)
        for (var j = left.Count - 1; j > i; j--)
        {
            if (!Touch(left[i].Spot, left[j].Spot))
                continue;

            merges.Add(new PileMerge(left[i].Index, left[j].Index));
            var grown = left[i].Spot with { Count = left[i].Spot.Count + left[j].Spot.Count };
            left[i] = (left[i].Index, grown);
            left.RemoveAt(j);
        }

        return merges;
    }

    private static bool Touch(PileSpot a, PileSpot b)
    {
        var reach = (CardBundleRules.PileRadius(a.Count) + CardBundleRules.PileRadius(b.Count)) * MergeShare;
        var height = Math.Max(CardBundleRules.PileHeight(a.Count), CardBundleRules.PileHeight(b.Count));
        return Flat(a.At - b.At).Length() <= reach && Math.Abs(a.At.Y - b.At.Y) <= height;
    }

    private static Vector2 Flat(Vector3 offset) => new(offset.X, offset.Z);
}
