using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

/// <summary>
/// Keeps the grid map's top layer to the auto-tiles each cell's biome names on its foreground list: any other
/// auto-tile cannot be drawn there. A tile with no auto-tile variants is left alone, so a cell can always draw no
/// auto-tile at all.
/// </summary>
/// <remarks>
/// A biome whose list names none of the candidate auto-tiles is not steered, which covers the biomes with no list and
/// the tiles.json fallback. Only the grid map's foreground phase registers this constraint.
/// </remarks>
public sealed class BiomeForegroundListConstraint : IWfcConstraint
{
    private readonly IReadOnlySet<string> _autoTiles;
    private readonly string[,] _biomeIdAt;
    private readonly Dictionary<string, IReadOnlySet<string>> _listsByBiome;

    /// <param name="biomes">The biomes whose foreground lists steer the top layer.</param>
    /// <param name="biomeAt">The biome of a cell. It is read once per cell, when the constraint is built.</param>
    /// <param name="size">The map size in cells.</param>
    /// <param name="autoTiles">The auto-tiles the solve can draw.</param>
    public BiomeForegroundListConstraint(
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> biomeAt,
        Vector2I size,
        IReadOnlySet<string> autoTiles)
    {
        _autoTiles = autoTiles;
        _listsByBiome = biomes.Biomes
            .Where(biome => biome.ForegroundTiles.Any(autoTiles.Contains))
            .ToDictionary(biome => biome.Id, biome => biome.ForegroundTiles);
        _biomeIdAt = BiomeGroundListConstraint.BiomeIdsByCell(biomeAt, size);
    }

    public float GetProbabilityModifier(WfcConstraintContext context)
    {
        // The list is read by cell position, so only a grid topology is steered.
        if (context.Topology is not WfcGrid grid || !_autoTiles.Contains(context.TileId))
            return 1.0f;

        var position = grid.CellIdToPosition(context.CellId);
        if (!_listsByBiome.TryGetValue(_biomeIdAt[position.Y, position.X], out var list))
            return 1.0f;

        return list.Contains(context.TileId) ? 1.0f : 0.0f;
    }
}
