using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The fog of war of the world map as plain state: a cell is hidden until the session sees it, revealed once seen
/// and visible while in sight, and each change reports the cells it moved.
/// </summary>
[TestSuite]
public class FogGridTest
{
    [TestCase]
    public static void ACoveredMapStartsHiddenEverywhere()
    {
        var grid = Covered(3, 2);

        AssertThat(grid.CellCount).IsEqual(6);
        AssertThat(Enumerable.Range(0, 6).All(cell => grid.GetState(cell) == FogState.Hidden)).IsTrue();
        AssertThat(grid.SeenCells.Count).IsEqual(0);
    }

    [TestCase]
    public static void AnIdTheMapDoesNotHaveIsHidden()
    {
        AssertThat(Covered(2, 2).GetState(99)).IsEqual(FogState.Hidden);
    }

    [TestCase]
    public static void TheSessionsSetsMakeVisibleCellsVisibleAndOtherSeenCellsRevealed()
    {
        var grid = Covered(3, 1);

        var changed = grid.Apply(new HashSet<int> { 0, 1 }, new HashSet<int> { 1 });

        AssertThat(grid.GetState(0)).IsEqual(FogState.Revealed);
        AssertThat(grid.GetState(1)).IsEqual(FogState.Visible);
        AssertThat(grid.GetState(2)).IsEqual(FogState.Hidden);
        AssertThat(changed.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1);
        AssertThat(grid.CurrentlyVisibleCells.ToArray()).ContainsExactly(1);
        AssertThat(grid.SeenCells.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1);
    }

    [TestCase]
    public static void ASecondUpdateWithTheSameSetsChangesNothing()
    {
        var grid = Covered(3, 1);
        grid.Apply(new HashSet<int> { 0, 1 }, new HashSet<int> { 1 });

        var changed = grid.Apply(new HashSet<int> { 0, 1 }, new HashSet<int> { 1 });

        AssertThat(changed.Count).IsEqual(0);
    }

    [TestCase]
    public static void ACellThatLeavesSightIsRevealedAndNoLongerCurrentlyVisible()
    {
        var grid = Covered(2, 1);
        grid.Apply(new HashSet<int> { 0 }, new HashSet<int> { 0 });

        var changed = grid.Apply(new HashSet<int> { 0 }, new HashSet<int>());

        AssertThat(grid.GetState(0)).IsEqual(FogState.Revealed);
        AssertThat(changed.ToArray()).ContainsExactly(0);
        AssertThat(grid.CurrentlyVisibleCells.Count).IsEqual(0);
        AssertThat(grid.SeenCells.ToArray()).ContainsExactly(0);
    }

    [TestCase]
    public static void RevealingAllMakesEveryCellVisibleAndReportsOnlyTheOnesThatChanged()
    {
        var grid = Covered(2, 2);
        grid.Apply(new HashSet<int> { 3 }, new HashSet<int> { 3 });

        var changed = grid.RevealAll();

        AssertThat(changed.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1, 2);
        AssertThat(Enumerable.Range(0, 4).All(cell => grid.GetState(cell) == FogState.Visible)).IsTrue();
        AssertThat(grid.SeenCells.Count).IsEqual(4);
        AssertThat(grid.CurrentlyVisibleCells.Count).IsEqual(4);
    }

    [TestCase]
    public static void HidingAllForgetsWhatWasSeenAndReportsTheCellsThatChanged()
    {
        var grid = Covered(2, 2);
        grid.Apply(new HashSet<int> { 0, 1 }, new HashSet<int> { 0 });

        var changed = grid.HideAll();

        AssertThat(changed.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1);
        AssertThat(grid.SeenCells.Count).IsEqual(0);
        AssertThat(grid.CurrentlyVisibleCells.Count).IsEqual(0);
        AssertThat(grid.GetState(0)).IsEqual(FogState.Hidden);
    }

    [TestCase]
    public static void ClearingForgetsTheMapSoNoCellIsCovered()
    {
        var grid = Covered(2, 2);
        grid.RevealAll();

        grid.Clear();

        AssertThat(grid.CellCount).IsEqual(0);
        AssertThat(grid.GetState(0)).IsEqual(FogState.Hidden);
        AssertThat(grid.SeenCells.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheOpacityOfAFogSpriteFollowsTheStateAndHiddenCellsKeepTheirs()
    {
        AssertThat(FogGrids.OpacityAfterUpdate(FogState.Visible)).IsEqual(0f);
        AssertThat(FogGrids.OpacityAfterUpdate(FogState.Revealed)).IsEqual(0.5f);
        AssertThat(FogGrids.OpacityAfterUpdate(FogState.Hidden)).IsNull();
        AssertThat(FogGrids.HiddenOpacity).IsEqual(0.9f);
    }

    private static IFogGrid Covered(int width, int height)
    {
        var grid = FogGrids.Create();
        grid.Cover(width, height);
        return grid;
    }
}
