using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers.Soft;
using CardCleaner.Scripts.Core.Randomness;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc.Constraints;

[TestSuite]
public class ConstraintMigrationTest
{
    private WfcGrid _grid = null!;
    private BlobSizeTracker _tracker = null!;

    [BeforeTest]
    public void Setup()
    {
        _grid = new WfcGrid(10, 10, new[] { "grass", "water", "sand" });
        _tracker = new BlobSizeTracker();
    }

    [TestCase]
    public void DiminishingReturns_ImplementsOnlyIWfcConstraint()
    {
        var modifier = new DiminishingReturnsSoftModifier(_tracker);

        // Verify it implements IWfcConstraint
        AssertThat(modifier is IWfcConstraint).IsTrue();

        // Verify ISoftModifier interface is gone (class only implements IWfcConstraint)
        var interfaces = typeof(DiminishingReturnsSoftModifier).GetInterfaces();
        AssertThat(interfaces.Length).IsEqual(1);
        AssertThat(interfaces[0].Name).IsEqual("IWfcConstraint");
    }

    [TestCase]
    public static void Novelty_ImplementsOnlyIWfcConstraint()
    {
        var modifier = new NoveltySoftModifier();

        // Verify it implements IWfcConstraint
        AssertThat(modifier is IWfcConstraint).IsTrue();

        // Verify ISoftModifier interface is gone
        var interfaces = typeof(NoveltySoftModifier).GetInterfaces();
        AssertThat(interfaces.Length).IsEqual(1);
        AssertThat(interfaces[0].Name).IsEqual("IWfcConstraint");
    }

    [TestCase]
    public static void Compactness_ImplementsOnlyIWfcConstraint()
    {
        var modifier = new CompactnessSoftModifier();

        // Verify it implements IWfcConstraint
        AssertThat(modifier is IWfcConstraint).IsTrue();

        // Verify ISoftModifier interface is gone
        var interfaces = typeof(CompactnessSoftModifier).GetInterfaces();
        AssertThat(interfaces.Length).IsEqual(1);
        AssertThat(interfaces[0].Name).IsEqual("IWfcConstraint");
    }

    [TestCase]
    public void AdjacencyConstraint_ValidAdjacency_ReturnsOne()
    {
        // Create rules where grass and water can be adjacent
        var rules = new WfcAdjacencyRules(new[] { ("grass", "water"), ("water", "sand") });
        var constraint = new AdjacencyConstraint(rules);

        // Collapse a neighbor as water
        _grid.GetCell(5, 5).CollapseTo("water");

        var context = new WfcConstraintContext
        {
            CellId = _grid.PositionToCellId(new Vector2I(5, 6)),
            TileId = "grass", // grass can be adjacent to water
            Topology = _grid
        };

        var result = constraint.GetProbabilityModifier(context);

        AssertFloat(result).IsEqual(1.0f);
    }

    [TestCase]
    public void AdjacencyConstraint_InvalidAdjacency_ReturnsZero()
    {
        // Create rules where grass and water can be adjacent, but grass and sand cannot
        var rules = new WfcAdjacencyRules(new[] { ("grass", "water"), ("water", "sand") });
        var constraint = new AdjacencyConstraint(rules);

        // Collapse a neighbor as sand
        _grid.GetCell(5, 5).CollapseTo("sand");

        var context = new WfcConstraintContext
        {
            CellId = _grid.PositionToCellId(new Vector2I(5, 6)),
            TileId = "grass", // grass cannot be adjacent to sand (not in rules)
            Topology = _grid
        };

        var result = constraint.GetProbabilityModifier(context);

        AssertFloat(result).IsEqual(0.0f);
    }

    [TestCase]
    public void WfcTileSelector_ConstraintList_AppliesMultiplicatively()
    {
        // A base weight of 1, so each weight read back is the product of the constraint values alone.
        var selector = new WfcTileSelector { DefaultTileWeight = 1f, NonBiomeTilePenalty = 1f };
        var halfConstraint = new TestHalfConstraint();
        selector.AddConstraint(halfConstraint);
        selector.AddConstraint(halfConstraint);
        var tiles = new List<string> { "grass", "water" };
        var cellId = _grid.PositionToCellId(new Vector2I(5, 5));
        var rng = RandomSources.Create(12345);

        var weights = selector.ComputeWeights(tiles, null, rng, null, cellId, _grid);
        var picked = selector.SelectTile(tiles, null, rng, null, cellId, _grid);

        // 0.5 x 0.5 = 0.25; keeping the smaller value or the mean would give 0.5, and no constraint 1.
        AssertFloat(weights["grass"]).IsEqual(0.25f);
        AssertFloat(weights["water"]).IsEqual(0.25f);
        AssertThat(picked).IsNotNull();
        // 2 tiles x 2 constraints, once for the weights and once for the pick
        AssertThat(halfConstraint.CallCount).IsEqual(8);
    }

    [TestCase]
    public static void WfcTileSelector_AddModifier_MethodDoesNotExist()
    {
        // Verify legacy AddModifier method is gone
        var addModifierMethod = typeof(WfcTileSelector).GetMethod("AddModifier");
        AssertThat(addModifierMethod).IsNull();
    }

    [TestCase]
    public static void WfcTileSelector_ClearModifiers_MethodDoesNotExist()
    {
        // Verify legacy ClearModifiers method is gone
        var clearModifiersMethod = typeof(WfcTileSelector).GetMethod("ClearModifiers");
        AssertThat(clearModifiersMethod).IsNull();
    }

    private sealed class TestHalfConstraint : IWfcConstraint
    {
        public int CallCount { get; private set; }

        public float GetProbabilityModifier(WfcConstraintContext context)
        {
            CallCount++;
            return 0.5f;
        }
    }
}
