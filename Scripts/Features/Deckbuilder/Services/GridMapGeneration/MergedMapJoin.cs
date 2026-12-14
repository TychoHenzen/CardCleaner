using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// The solves judge connectivity on their own layer, and the foreground then covers part of the background, so the
/// merged map the player walks on can still split into walkable areas that cannot reach each other. This opens the
/// fewest blocked cells that make it one area.
/// </summary>
internal static class MergedMapJoin
{
    /// <summary>
    /// Opens the blocked cells of the merged map that join its walkable areas, and returns how many it opened.
    /// </summary>
    /// <param name="terrain">The layers of the map. An opened cell changes in all three.</param>
    /// <param name="tiles">Tells which tiles can be walked on.</param>
    /// <param name="openTileId">The passable tile an opened cell becomes.</param>
    public static int Join(TwoPhaseWfcResult terrain, ITileCatalog tiles, string openTileId)
    {
        var merged = terrain.MergedGrid;
        var walkable = new bool[merged.GetLength(0), merged.GetLength(1)];
        for (var y = 0; y < walkable.GetLength(0); y++)
        for (var x = 0; x < walkable.GetLength(1); x++)
            walkable[y, x] = tiles.IsPassable(merged[y, x]);

        // ASSUMPTION: the open tile fits any cell it opens. It is the catalog's plain passable fill, so an opened cell
        // loses its wall and any foreground auto-tile over it, and shows no biome detail.
        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);
        foreach (var cell in opened)
            OpenCell(terrain, cell, openTileId);

        if (opened.Count > 0)
            ILog.Print($"[WFC] Opened {opened.Count} blocked cells to join the walkable areas of the merged map");
        return opened.Count;
    }

    /// <summary>Makes a cell the given tile in every layer, with no foreground tile drawn over it.</summary>
    public static void OpenCell(TwoPhaseWfcResult terrain, Vector2I cell, string tileId)
    {
        terrain.BackgroundLayer[cell.Y, cell.X] = tileId;
        terrain.ForegroundLayer[cell.Y, cell.X] = GridMapWfcGenerator.NoForegroundTile;
        terrain.MergedGrid[cell.Y, cell.X] = tileId;
    }
}
