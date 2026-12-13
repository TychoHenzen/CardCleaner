using System.Linq;
using static CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration.GridMapJoinFixture;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// The grid map's merged terrain with the generator's connectivity rule on and off. The two WFC solves are fixed
/// results, so the merged map has a known wall (see <see cref="GridMapJoinFixture"/> for the row letters).
/// </summary>
[TestSuite]
public class GridMapJoinTest
{
    [TestCase]
    public static void ABackgroundWallThatSplitsTheMapIsOpenedWhenConnectivityIsOn()
    {
        var map = Generate(
            ConnectivityRule.On,
            background: new[] { "..#..", "..#..", "..#.." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(2);
        AssertThat(map.PassableTiles.Count).IsEqual(13);
        AssertThat(WalkableGrids.IsOneArea(map.PassableTiles)).IsTrue();
    }

    [TestCase]
    public static void AForegroundWallThatSplitsTheMapIsOpenedInEveryLayer()
    {
        var map = Generate(
            ConnectivityRule.On,
            background: new[] { ".....", ".....", "....." },
            foreground: new[] { "..L..", "..L..", "..L.." });

        var opened = Enumerable.Range(0, 3).Single(y => map.TileIds[y, 2] == Sand);
        AssertThat(CountOf(map.TileIds, "lake")).IsEqual(2);
        AssertThat(map.BackgroundLayer![opened, 2]).IsEqual(Sand);
        AssertThat(map.ForegroundLayer![opened, 2]).IsEqual("");
        AssertThat(WalkableGrids.IsOneArea(map.PassableTiles)).IsTrue();
    }

    [TestCase]
    public static void ASplitMapStaysSplitWhenConnectivityIsOff()
    {
        var map = Generate(
            ConnectivityRule.Off,
            background: new[] { "..#..", "..#..", "..#.." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(3);
        AssertThat(map.PassableTiles.Count).IsEqual(12);
        AssertThat(WalkableGrids.IsOneArea(map.PassableTiles)).IsFalse();
    }

    [TestCase]
    public static void AMapThatIsAlreadyOneAreaIsLeftAsItIs()
    {
        var map = Generate(
            ConnectivityRule.On,
            background: new[] { "..#..", "..#..", "....." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(2);
        AssertThat(map.PassableTiles.Count).IsEqual(13);
    }

    [TestCase]
    public static void TheSameSolvesGiveTheSameMapEveryTime()
    {
        string[] background = { "..#.#", "#.#..", "..#.#", "##..." };
        string[] foreground = { ".....", ".L...", ".....", "....." };

        var first = Generate(ConnectivityRule.On, background, foreground);
        var second = Generate(ConnectivityRule.On, background, foreground);

        AssertThat(first.TileIds.Cast<string>().SequenceEqual(second.TileIds.Cast<string>())).IsTrue();
        AssertThat(first.PassableTiles.SequenceEqual(second.PassableTiles)).IsTrue();
        AssertThat(WalkableGrids.IsOneArea(first.PassableTiles)).IsTrue();
    }
}
