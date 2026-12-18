using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// WorldMapBuildPlan: the start cell defaults to 0, and the viewport parts and the fog follow their own switches.
/// </summary>
[TestSuite]
public class WorldMapBuildPlanTest
{
    [TestCase]
    public void TheStartCellIsTheGeneratorsWhenItPlacedOne()
    {
        AssertThat(WorldMapBuildPlan.For(7, true, true).StartCell).IsEqual(7);
    }

    [TestCase]
    public void TheStartCellDefaultsToZeroWhenTheGeneratorPlacedNone()
    {
        AssertThat(WorldMapBuildPlan.For(null, true, true).StartCell).IsEqual(0);
    }

    [TestCase]
    public void TheViewportPartsAreBuiltOnlyWithAViewport()
    {
        AssertThat(WorldMapBuildPlan.For(1, true, false).BuildsViewportParts).IsTrue();
        AssertThat(WorldMapBuildPlan.For(1, false, false).BuildsViewportParts).IsFalse();
    }

    [TestCase]
    public void TheFogIsBuiltOnlyWhenFogOfWarIsEnabledAndIsIndependentOfTheViewport()
    {
        AssertThat(WorldMapBuildPlan.For(1, false, true).BuildsFog).IsTrue();
        AssertThat(WorldMapBuildPlan.For(1, true, false).BuildsFog).IsFalse();
    }
}
