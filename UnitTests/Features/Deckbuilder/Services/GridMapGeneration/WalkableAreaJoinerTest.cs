using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// Which blocked cells <see cref="WalkableAreaJoiner"/> opens so that all walkable ground is one area. A grid is
/// written as rows of text: '.' is walkable, '#' is blocked.
/// </summary>
[TestSuite]
public class WalkableAreaJoinerTest
{
    [TestCase]
    public static void GroundThatIsAlreadyOneAreaOpensNothing()
    {
        var walkable = WalkableGrids.FromRows("..#..", ".....", "#.#.#");

        AssertThat(WalkableAreaJoiner.FindCellsToOpen(walkable)).IsEmpty();
    }

    [TestCase]
    public static void AGridWithNoWalkableCellOpensNothing()
    {
        AssertThat(WalkableAreaJoiner.FindCellsToOpen(WalkableGrids.FromRows("###", "###"))).IsEmpty();
    }

    [TestCase]
    public static void TwoAreasApartByOneWallCellOpenThatCell()
    {
        var walkable = WalkableGrids.FromRows("..#..", "..#..");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0].X).IsEqual(2);
        AssertThat(WalkableGrids.IsOneArea(WalkableGrids.WalkableCells(walkable).Concat(opened))).IsTrue();
    }

    [TestCase]
    public static void AreasApartByAThickWallAndAThinSpotOpenOnlyTheThinSpot()
    {
        // The wall between the two blocks is two cells thick in rows 0 and 2, and one cell thick in row 1.
        var walkable = WalkableGrids.FromRows("..##..", "...#..", "..##..");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0]).IsEqual(new Vector2I(3, 1));
    }

    [TestCase]
    public static void AWallColumnBetweenTwoAreasOpensOneCellOfTheColumn()
    {
        var opened = WalkableAreaJoiner.FindCellsToOpen(WalkableGrids.FromRows("...#.", "...#.", "...#."));

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0].X).IsEqual(3);
    }

    [TestCase]
    public static void AreasThatTouchOnlyAtACornerAreTwoAreas()
    {
        var walkable = WalkableGrids.FromRows(".#", "#.");

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(WalkableGrids.IsOneArea(WalkableGrids.WalkableCells(walkable).Concat(opened))).IsTrue();
    }

    [TestCase]
    public static void AChainOfAreasIsJoinedWithOneCellBetweenEachPair()
    {
        AssertThat(WalkableAreaJoiner.FindCellsToOpen(WalkableGrids.FromRows(".#.#.#.")).Count).IsEqual(3);
    }

    [TestCase]
    public static void AnOpenedPathThatAlreadyTouchesAnotherAreaJoinsThatAreaWithoutOpeningMore()
    {
        // Opening the one wall cell between the left block and the right pair also touches the lone cell above it.
        var opened = WalkableAreaJoiner.FindCellsToOpen(WalkableGrids.FromRows("##.##", "..#..", "...##"));

        AssertThat(opened.Count).IsEqual(1);
        AssertThat(opened[0]).IsEqual(new Vector2I(2, 1));
    }
}
