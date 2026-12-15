using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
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
    /// <param name="context">
    /// Tells which tiles can be walked on, and gives each opened cell its tile (<see cref="OpenTileFor"/>).
    /// </param>
    public static int Join(TwoPhaseWfcResult terrain, GridMapGenerationContext context)
    {
        var merged = terrain.MergedGrid;
        var walkable = new bool[merged.GetLength(0), merged.GetLength(1)];
        for (var y = 0; y < walkable.GetLength(0); y++)
        for (var x = 0; x < walkable.GetLength(1); x++)
            walkable[y, x] = context.Tiles.IsPassable(merged[y, x]);

        var opened = WalkableAreaJoiner.FindCellsToOpen(walkable);
        foreach (var cell in opened)
            OpenCell(terrain, cell, OpenTileFor(context, cell));

        if (opened.Count > 0)
            ILog.Print($"[WFC] Opened {opened.Count} blocked cells to join the walkable areas of the merged map");
        return opened.Count;
    }

    /// <summary>
    /// The tile an opened cell becomes: a walkable ground tile drawn by weight from the passable list of the cell's
    /// biome, with the map's seeded random source. A list that names no such tile, as under the tiles.json fallback,
    /// gives the catalog's default passable tile and draws no number.
    /// </summary>
    public static string OpenTileFor(GridMapGenerationContext context, Vector2I cell)
    {
        var ground = new TilePool.Builder();
        foreach (var entry in context.BiomeProvider.GetBiomeAt(cell).PassableTiles.Entries)
        {
            if (entry.Weight > 0f &&
                context.Tiles.GetTile(entry.TileId) is { IsPassable: true, HasAutoTileVariants: false })
                ground.Add(entry.TileId, entry.Weight);
        }

        return TilePoolSelection.SelectRandom(ground.Build(), context.Rng) ?? context.DefaultPassableTileId;
    }

    /// <summary>Makes a cell the given tile in every layer, with no foreground tile drawn over it.</summary>
    public static void OpenCell(TwoPhaseWfcResult terrain, Vector2I cell, string tileId)
    {
        terrain.BackgroundLayer[cell.Y, cell.X] = tileId;
        terrain.ForegroundLayer[cell.Y, cell.X] = GridMapWfcGenerator.NoForegroundTile;
        terrain.MergedGrid[cell.Y, cell.X] = tileId;
    }
}
