using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Selectors;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

/// <summary>
/// WfcTileBudget holds the combined weight of a group of tiles at what its baseline tiles weigh, so a tile that joins
/// the group later shares that weight and does not add to it (#733). It leaves a group made of baseline tiles alone,
/// and it leaves every tile outside the group alone.
/// </summary>
[TestSuite]
public class WfcTileBudgetTest
{
    private static readonly HashSet<string> Group = new() { "a", "b", "c", "d" };
    private static readonly HashSet<string> Baseline = new() { "a", "b" };

    [TestCase]
    public static void AGroupTileOutsideTheBaselineSharesTheBaselineWeight()
    {
        var candidates = new List<(string tileId, float weight)> { ("a", 1f), ("b", 2f), ("c", 6f), ("x", 5f) };

        new WfcTileBudget(Group, Baseline).Apply(candidates);

        // The baseline tiles weighed 3 together, so the three group tiles still weigh 3, in the ratio they had.
        AssertThat(candidates.Where(c => Group.Contains(c.tileId)).Sum(c => c.weight)).IsEqual(3f);
        AssertFloat(candidates[0].weight).IsEqualApprox(1f / 3f, 1e-6f);
        AssertFloat(candidates[1].weight).IsEqualApprox(2f / 3f, 1e-6f);
        AssertFloat(candidates[2].weight).IsEqualApprox(2f, 1e-6f);
        AssertThat(candidates[3].weight).IsEqual(5f);
    }

    [TestCase]
    public static void TheSameHoldsForTheWeightsOfACell()
    {
        var weights = new Dictionary<string, float> { ["a"] = 1f, ["b"] = 2f, ["c"] = 6f, ["x"] = 5f };

        new WfcTileBudget(Group, Baseline).Apply(weights);

        AssertFloat(weights["a"] + weights["b"] + weights["c"]).IsEqualApprox(3f, 1e-5f);
        AssertFloat(weights["c"] / weights["a"]).IsEqualApprox(6f, 1e-4f);
        AssertThat(weights["x"]).IsEqual(5f);
    }

    [TestCase]
    public static void MoreGroupTilesLeaveTheGroupsTotalWhereItWas()
    {
        var few = new List<(string tileId, float weight)> { ("a", 1.5f), ("b", 0.4f), ("c", 3f) };
        var many = new List<(string tileId, float weight)>(few) { ("d", 9f), ("e", 2.5f) };
        var budget = new WfcTileBudget(new HashSet<string>(Group) { "e" }, Baseline);

        budget.Apply(few);
        budget.Apply(many);

        AssertFloat(many.Sum(c => c.weight)).IsEqualApprox(few.Sum(c => c.weight), 1e-5f);
    }

    [TestCase]
    public static void AGroupOfBaselineTilesKeepsEveryWeightExactly()
    {
        var candidates = new List<(string tileId, float weight)> { ("a", 0.3f), ("b", 0.7f), ("x", 5f) };
        var weights = new Dictionary<string, float> { ["a"] = 0.3f, ["b"] = 0.7f, ["x"] = 5f };
        var budget = new WfcTileBudget(Baseline, Baseline);

        budget.Apply(candidates);
        budget.Apply(weights);

        AssertThat(candidates.Select(c => c.weight).ToArray()).IsEqual(new[] { 0.3f, 0.7f, 5f });
        AssertThat(weights["a"]).IsEqual(0.3f);
        AssertThat(weights["b"]).IsEqual(0.7f);
    }

    [TestCase]
    public static void ACellWhereNoBaselineTileWeighsAnythingIsLeftAlone()
    {
        var candidates = new List<(string tileId, float weight)> { ("a", 0f), ("c", 6f), ("d", 1f), ("x", 5f) };
        var withoutBaseline = new List<(string tileId, float weight)> { ("c", 6f), ("d", 1f) };
        var budget = new WfcTileBudget(Group, Baseline);

        budget.Apply(candidates);
        budget.Apply(withoutBaseline);

        AssertThat(candidates.Select(c => c.weight).ToArray()).IsEqual(new[] { 0f, 6f, 1f, 5f });
        AssertThat(withoutBaseline.Select(c => c.weight).ToArray()).IsEqual(new[] { 6f, 1f });
    }

    [TestCase]
    public static void TheSelectorAppliesTheBudgetToTheWeightsOfACell()
    {
        var selector = new WfcTileSelector();
        var rng = RandomSources.Create(7);
        var tiles = new List<string> { "a", "b", "c", "d", "x" };

        var unbudgeted = selector.ComputeWeights(tiles, null, rng);
        selector.TileBudget = new WfcTileBudget(Group, Baseline);
        var budgeted = selector.ComputeWeights(tiles, null, rng);

        // Every tile weighs 0.1 outside a biome pool, so the four group tiles weighed 0.4 and the baseline two 0.2.
        AssertFloat(Group.Sum(id => unbudgeted[id])).IsEqualApprox(0.4f, 1e-6f);
        AssertFloat(Group.Sum(id => budgeted[id])).IsEqualApprox(0.2f, 1e-6f);
        AssertThat(budgeted["x"]).IsEqual(unbudgeted["x"]);
    }

    [TestCase]
    public static void ClearingTheConstraintsDropsTheBudget()
    {
        var selector = new WfcTileSelector { TileBudget = new WfcTileBudget(Group, Baseline) };

        selector.ClearConstraints();

        AssertThat(selector.TileBudget).IsNull();
    }
}
