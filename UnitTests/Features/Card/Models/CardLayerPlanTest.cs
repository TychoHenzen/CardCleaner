using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Tests.Features.Card.Models;

[TestSuite]
public class CardLayerPlanTest
{
    [TestCase]
    public static void TheShaderGetsElevenLayersAndEightSocketsAndEightGems()
    {
        AssertThat(CardLayerPlan.ShaderOrder.Count).IsEqual(11 + 8 + 8);
    }

    [TestCase]
    public static void TheLastDrawnLayerComesFirstAndTheBaseLast()
    {
        AssertThat(CardLayerPlan.ShaderOrder[0]).IsEqual(new LayerRef(LayerKind.Gem, 7));
        AssertThat(CardLayerPlan.ShaderOrder[^1]).IsEqual(new LayerRef(LayerKind.CardBase));
    }

    [TestCase]
    public static void EveryLayerIsInTheOrderOnce()
    {
        AssertThat(CardLayerPlan.ShaderOrder.Distinct().Count()).IsEqual(CardLayerPlan.ShaderOrder.Count);
    }

    [TestCase]
    public static void TheArtIsDrawnAfterTheBackgroundAndBeforeTheSymbolInDrawOrder()
    {
        var order = CardLayerPlan.ShaderOrder.Reverse().ToList();

        AssertThat(order.IndexOf(new LayerRef(LayerKind.ImageBackground)))
            .IsLess(order.IndexOf(new LayerRef(LayerKind.Art)));
        AssertThat(order.IndexOf(new LayerRef(LayerKind.Art))).IsLess(order.IndexOf(new LayerRef(LayerKind.Symbol)));
    }

    [TestCase]
    public static void TheBaseShowsOnBothSidesTheArtOnTheFrontAndTheSymbolOnTheBack()
    {
        var cardBase = CardLayerPlan.SpecOf(new LayerRef(LayerKind.CardBase));
        var art = CardLayerPlan.SpecOf(new LayerRef(LayerKind.Art));
        var symbol = CardLayerPlan.SpecOf(new LayerRef(LayerKind.Symbol));

        AssertThat(cardBase.RenderOnFront && cardBase.RenderOnBack).IsTrue();
        AssertThat(art.RenderOnFront).IsTrue();
        AssertThat(art.RenderOnBack).IsFalse();
        AssertThat(symbol.RenderOnFront).IsFalse();
        AssertThat(symbol.RenderOnBack).IsTrue();
    }

    [TestCase]
    public static void EveryRegionLiesWithinTheCardAllowingSomeScalingUp()
    {
        foreach (var region in CardLayerPlan.ShaderOrder.Select(layer => CardLayerPlan.SpecOf(layer).Region))
        {
            AssertThat(region.Position.X).IsBetween(0f, 1f);
            AssertThat(region.Position.Y).IsBetween(0f, 1f);
            AssertThat(region.Size.X).IsBetween(0f, 1.1f);
            AssertThat(region.Size.Y).IsBetween(0f, 1.1f);
        }
    }

    [TestCase]
    public static void ASocketAndItsGemOccupyTheSameRegion()
    {
        for (var i = 0; i < CardLayerPlan.GemCount; i++)
            AssertThat(CardLayerPlan.SpecOf(new LayerRef(LayerKind.Gem, i)).Region)
                .IsEqual(CardLayerPlan.SpecOf(new LayerRef(LayerKind.GemSocket, i)).Region);
    }

    [TestCase]
    public static void TheEightGemsHaveRegionsOfTheirOwn()
    {
        var regions = Enumerable.Range(0, CardLayerPlan.GemCount)
            .Select(i => CardLayerPlan.SpecOf(new LayerRef(LayerKind.Gem, i)).Region).Distinct();

        AssertThat(regions.Count()).IsEqual(8);
    }

    [TestCase]
    public static void TheEnergyLayersOccupyTheSameSpace()
    {
        var container = CardLayerPlan.SpecOf(new LayerRef(LayerKind.EnergyContainer)).Region;

        AssertThat(CardLayerPlan.SpecOf(new LayerRef(LayerKind.EnergyFill1)).Region).IsEqual(container);
        AssertThat(CardLayerPlan.SpecOf(new LayerRef(LayerKind.EnergyFill2)).Region).IsEqual(container);
    }

    [TestCase]
    public static void TheEdgesAreTheSocketsAndGemsAndTheOrbIsItsThreeLayers()
    {
        AssertThat(CardLayerPlan.EdgeKinds).IsEqual(new[] { LayerKind.GemSocket, LayerKind.Gem });
        AssertThat(CardLayerPlan.OrbKinds.Count).IsEqual(3);
        AssertThat(CardLayerPlan.OrbKinds.Contains(LayerKind.EnergyContainer)).IsTrue();
        AssertThat(CardLayerPlan.OrbKinds.Contains(LayerKind.Art)).IsFalse();
    }
}
