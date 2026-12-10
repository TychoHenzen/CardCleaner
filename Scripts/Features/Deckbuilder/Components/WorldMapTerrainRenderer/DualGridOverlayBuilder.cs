using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Turns the two WFC layers of a grid map into the dual-grid overlays the terrain renderer draws: one entry per
/// visual tile, holding its base tile, its top auto-tile and its Corner16 bitmask. Visual tile (x, y) covers the
/// corner that data cells (x - 1, y - 1) to (x, y) share, so the renderer draws it half a cell up and left.
/// </summary>
internal sealed class DualGridOverlayBuilder
{
    private readonly ITileRegistry _registry;
    private readonly string _defaultPassableTileId;

    public DualGridOverlayBuilder(ITileRegistry registry, string defaultPassableTileId)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _defaultPassableTileId = defaultPassableTileId
            ?? throw new ArgumentNullException(nameof(defaultPassableTileId));
    }

    /// <summary>
    /// The default passable tile id the map generator used: the registry's own default when it has one, else "floor".
    /// </summary>
    public static string ResolveDefaultPassableTileId(ITileRegistry registry)
    {
        // ASSUMPTION: this is the id GridTerrainPhase handed to the generation context (metadata default, else
        // "floor"), so the renderer fills the same base tiles the generator filled.
        return registry is ITileMetadataProvider metadata
            ? metadata.GetDefaultPassableTileId() ?? "floor"
            : "floor";
    }

    public Dictionary<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)> Build(
        string[,] backgroundLayer,
        string[,] foregroundLayer,
        Vector2I size)
    {
        var visualWidth = size.X + 1;
        var visualHeight = size.Y + 1;
        var overlays = new Dictionary<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)>();

        for (var vy = 0; vy < visualHeight; vy++)
        for (var vx = 0; vx < visualWidth; vx++)
        {
            var visualPosition = new Vector2I(vx, vy);
            var foregroundCorners = SampleCorners(foregroundLayer, size, visualPosition);
            var backgroundCorners = SampleCorners(backgroundLayer, size, visualPosition);
            var topTerrain = FindDominantAutoTile(foregroundCorners);
            var baseTerrain = BaseGroundRule.Pick(backgroundCorners, _registry);

            baseTerrain ??= _defaultPassableTileId;
            topTerrain ??= baseTerrain;

            var bitmask = ComputeTransitionBitmask(foregroundCorners, topTerrain);
            overlays[visualPosition] = (baseTerrain, topTerrain, bitmask);
        }

        return overlays;
    }

    // The corners in the order north-west, north-east, south-west, south-east.
    private static string[] SampleCorners(string[,] grid, Vector2I size, Vector2I visual)
    {
        return new[]
        {
            GetCellSafe(grid, size, visual + new Vector2I(-1, -1)),
            GetCellSafe(grid, size, visual + new Vector2I(0, -1)),
            GetCellSafe(grid, size, visual + new Vector2I(-1, 0)),
            GetCellSafe(grid, size, visual)
        };
    }

    private string? FindDominantAutoTile(IReadOnlyList<string> corners)
    {
        string? topTerrain = null;
        var topDominance = -1;

        foreach (var corner in corners)
        {
            if (string.IsNullOrEmpty(corner))
                continue;

            var tile = _registry.GetTile(corner);
            if (tile?.HasAutoTileVariants == true && tile.Dominance > topDominance)
            {
                topTerrain = corner;
                topDominance = tile.Dominance;
            }
        }

        return topTerrain;
    }

    private int ComputeTransitionBitmask(IReadOnlyList<string> foregroundCorners, string topTerrain)
    {
        var bitmask = 0;
        if (_registry.AreSameTerrainType(foregroundCorners[1], topTerrain))
            bitmask |= (int)NeighborCorner.NorthEast;
        if (_registry.AreSameTerrainType(foregroundCorners[3], topTerrain))
            bitmask |= (int)NeighborCorner.SouthEast;
        if (_registry.AreSameTerrainType(foregroundCorners[2], topTerrain))
            bitmask |= (int)NeighborCorner.SouthWest;
        if (_registry.AreSameTerrainType(foregroundCorners[0], topTerrain))
            bitmask |= (int)NeighborCorner.NorthWest;
        return bitmask;
    }

    private static string GetCellSafe(string[,] grid, Vector2I size, Vector2I cell)
    {
        return grid[Math.Clamp(cell.Y, 0, size.Y - 1), Math.Clamp(cell.X, 0, size.X - 1)];
    }
}
