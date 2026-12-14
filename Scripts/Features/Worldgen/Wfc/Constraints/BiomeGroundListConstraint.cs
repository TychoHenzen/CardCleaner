using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

/// <summary>
/// Draws each cell's ground from the passable tile list of the biome the cell falls in: a tile on the list gets its
/// list weight as the modifier, and any other tile gets 0, so it cannot be drawn there.
/// </summary>
/// <remarks>
/// A biome whose list names none of the candidate tiles is not steered: every tile gets 1 there. That keeps a
/// catalog that holds none of the list's names, such as the tiles.json fallback, making the map it made before. Only
/// the grid map's ground phase registers this constraint. The foreground phase registers
/// <see cref="BiomeForegroundListConstraint"/> instead, and the irregular mesh map registers neither.
/// </remarks>
public sealed class BiomeGroundListConstraint : IWfcConstraint
{
    private readonly string[,] _biomeIdAt;
    private readonly Dictionary<string, Dictionary<string, float>> _weightsByBiome;

    /// <param name="biomes">The biomes whose passable lists steer the ground.</param>
    /// <param name="biomeAt">The biome of a cell. It is read once per cell, when the constraint is built.</param>
    /// <param name="size">The map size in cells.</param>
    /// <param name="candidateTiles">The tiles the solve can draw; a list name outside it steers nothing.</param>
    public BiomeGroundListConstraint(
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> biomeAt,
        Vector2I size,
        IReadOnlySet<string> candidateTiles)
    {
        _weightsByBiome = WeightsByBiome(biomes, candidateTiles);
        _biomeIdAt = BiomeIdsByCell(biomeAt, size);
    }

    public float GetProbabilityModifier(WfcConstraintContext context)
    {
        // The list is read by cell position, so only a grid topology is steered.
        if (context.Topology is not WfcGrid grid)
            return 1.0f;

        var position = grid.CellIdToPosition(context.CellId);
        if (!_weightsByBiome.TryGetValue(_biomeIdAt[position.Y, position.X], out var weights))
            return 1.0f;

        return weights.GetValueOrDefault(context.TileId);
    }

    /// <summary>The list weight of each drawable tile, for each biome whose list names at least one.</summary>
    private static Dictionary<string, Dictionary<string, float>> WeightsByBiome(
        BiomeSet biomes, IReadOnlySet<string> candidateTiles)
    {
        var byBiome = new Dictionary<string, Dictionary<string, float>>();
        foreach (var biome in biomes.Biomes)
        {
            var weights = new Dictionary<string, float>();
            foreach (var entry in biome.PassableTiles.Entries.Where(entry => entry.Weight > 0f))
            {
                if (candidateTiles.Contains(entry.TileId))
                    weights[entry.TileId] = weights.GetValueOrDefault(entry.TileId) + entry.Weight;
            }

            if (weights.Count > 0)
                byBiome[biome.Id] = weights;
        }

        return byBiome;
    }

    /// <summary>The biome id of every cell, indexed [y, x].</summary>
    internal static string[,] BiomeIdsByCell(Func<Vector2I, BiomeDefinition> biomeAt, Vector2I size)
    {
        var biomeIds = new string[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            biomeIds[y, x] = biomeAt(new Vector2I(x, y)).Id;

        return biomeIds;
    }
}
