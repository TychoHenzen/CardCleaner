using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// Finds the blocked cells to open so that all the walkable ground of a finished grid map is one 4-connected area.
/// The largest area stays as it is, and each other area is joined to the joined ground along the path through the
/// fewest blocked cells. It reads no random numbers, and cells and neighbours are visited in a fixed order, so the same
/// grid always gives the same cells.
/// </summary>
internal static class WalkableAreaJoiner
{
    /// <summary>
    /// The blocked cells to open, in the order they are opened. Empty when the walkable cells already form one area,
    /// or when none is walkable.
    /// </summary>
    /// <param name="walkable">Whether each cell can be walked on, indexed as [row, column].</param>
    public static List<Vector2I> FindCellsToOpen(bool[,] walkable)
    {
        var opened = new List<Vector2I>();
        var grid = new AreaGrid(walkable);
        if (grid.AreaCount <= 1)
            return opened;

        grid.JoinLargest();
        var joinedAnother = true;
        while (joinedAnother)
            joinedAnother = JoinNearestArea(grid, opened);

        return opened;
    }

    /// <summary>
    /// Opens the blocked cells between the joined ground and the nearest area outside it, and joins that area. Returns
    /// false once no area is left outside the joined ground. Every cell can be entered, so an area outside it is always
    /// found.
    /// </summary>
    private static bool JoinNearestArea(AreaGrid grid, List<Vector2I> opened)
    {
        if (new AreaPathSearch(grid).Run() is not { } path)
            return false;

        var area = grid.AreaOf(path.Reached);
        foreach (var cell in path.BlockedCells)
        {
            opened.Add(cell);
            grid.Open(cell, area);
        }

        grid.JoinArea(area);
        return true;
    }
}
