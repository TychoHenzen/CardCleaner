using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Customers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Customers;

[TestSuite]
public class VisitBriefingTest
{
    private const ulong Seed = 77UL;
    private static readonly IReadOnlyList<Vector3> NoPoints = Array.Empty<Vector3>();

    // Asking at the market price always buys, so every planned pick is claimed.
    private static IReadOnlyList<ShelfOffer> Offers(params string[] ids) =>
        ids.Select(id => new ShelfOffer(id, 4, 4)).ToList();

    [TestCase]
    public static void TheDrawsComeInTheOrderWishPlanMethodLook()
    {
        var offers = Offers("a", "b", "c", "d");
        var expected = new Pcg32Random(Seed);
        var plan = ShoppingPlanner.Plan(offers, new HashSet<string>(), ShoppingPlanner.DrawWish(expected), expected);
        var method = expected.RandiRange(0, 1) == 0 ? PaymentMethod.Card : PaymentMethod.Cash;
        var look = expected.RandiRange(0, 11);

        var brief = VisitBriefings.Create().Draw(offers, () => NoPoints, 12, new Pcg32Random(Seed));

        AssertThat(brief.Plan.Select(pick => pick.Offer.OfferId)).ContainsExactly(plan.Select(p => p.Offer.OfferId));
        AssertThat(brief.Method).IsEqual(method);
        AssertThat(brief.Look).IsEqual(look);
    }

    [TestCase]
    public static void WithNoLooksNothingIsDrawnForTheLook()
    {
        var rng = new Pcg32Random(Seed);
        var same = new Pcg32Random(Seed);

        var brief = VisitBriefings.Create().Draw(Offers("a"), () => NoPoints, 0, rng);

        AssertThat(brief.Look).IsNull();
        ShoppingPlanner.Plan(Offers("a"), new HashSet<string>(), ShoppingPlanner.DrawWish(same), same);
        same.RandiRange(0, 1);
        AssertThat(rng.Randi()).IsEqual(same.Randi());
    }

    [TestCase]
    public static void AnOfferOneCustomerClaimedIsNotPlannedForTheNextUntilTheFirstFinishes()
    {
        var briefing = VisitBriefings.Create();
        var offers = Offers("a", "b", "c");
        var first = briefing.Draw(offers, () => NoPoints, 0, new Pcg32Random(1UL));
        var second = briefing.Draw(offers, () => NoPoints, 0, new Pcg32Random(2UL));

        AssertThat(first.Claims.Intersect(second.Claims).Count()).IsEqual(0);
        AssertThat(briefing.ClaimedCount).IsEqual(first.Claims.Count + second.Claims.Count);

        briefing.Release(first.Claims);

        AssertThat(briefing.ClaimedCount).IsEqual(second.Claims.Count);
    }

    [TestCase]
    public static void ACustomerWithAPlanBrowsesNowhere()
    {
        var points = new[] { new Vector3(1f, 0f, 1f) };

        var brief = VisitBriefings.Create().Draw(Offers("a"), () => points, 0, new Pcg32Random(Seed));

        AssertThat(brief.Plan.Count).IsGreater(0);
        AssertBool(brief.Browse.HasValue).IsFalse();
    }

    [TestCase]
    public static void CustomersWithNothingToBuyTakeTheBrowsePointsInTurn()
    {
        var briefing = VisitBriefings.Create();
        var points = new[] { new Vector3(1f, 0f, 1f), new Vector3(2f, 0f, 2f) };

        var turns = Enumerable.Range(0, 3)
            .Select(i => briefing.Draw(Offers(), () => points, 0, new Pcg32Random((ulong)i)).Browse)
            .ToList();

        AssertThat(turns).ContainsExactly(points[0], points[1], points[0]);
    }

    [TestCase]
    public static void WithNoBrowsePointsAnEmptyHandedCustomerHasNoneToGoTo()
    {
        var brief = VisitBriefings.Create().Draw(Offers(), () => NoPoints, 0, new Pcg32Random(Seed));

        AssertBool(brief.Browse.HasValue).IsFalse();
    }
}
