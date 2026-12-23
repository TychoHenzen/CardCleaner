using CardCleaner.Scripts.Features.Shop.Building;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Building;

[TestSuite]
public class NavigationBakeTest
{
    [TestCase]
    public void TheFirstBakeWaitsUntilTheSceneIsReady()
    {
        AssertThat(NavigationBake.WaitsForScene(false)).IsTrue();
        AssertThat(NavigationBake.WaitsForScene(true)).IsFalse();
    }

    [TestCase]
    public void AgentsFitWholeCellsOfTheBake()
    {
        AssertThat(NavigationBake.AgentHeightMeters / NavigationBake.BakeCellHeight).IsEqual(8f);
    }

    [TestCase]
    public void AnEmptyPathReachesNothing()
    {
        AssertThat(NavigationBake.Reaches([], Vector3.Zero)).IsFalse();
    }

    [TestCase]
    public void APathEndingNearTheTargetReachesItAndHeightIsIgnored()
    {
        var target = new Vector3(4f, 0.9f, 2f);

        AssertThat(NavigationBake.Reaches([Vector3.Zero, new Vector3(4.4f, 0f, 2f)], target)).IsTrue();
        AssertThat(NavigationBake.Reaches([new Vector3(4f, 7f, 2f)], target)).IsTrue();
    }

    [TestCase]
    public void APathEndingFartherThanTheToleranceDoesNot()
    {
        var target = new Vector3(4f, 0f, 2f);

        AssertThat(NavigationBake.Reaches([new Vector3(4.6f, 0f, 2f)], target)).IsFalse();
        AssertThat(NavigationBake.Reaches([new Vector3(4.5f, 0f, 2f)], target)).IsTrue();
    }
}
