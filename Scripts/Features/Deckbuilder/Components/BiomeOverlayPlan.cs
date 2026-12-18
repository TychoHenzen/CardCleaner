using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the map that the biome overlay tints, and the biome whose color tints it.</summary>
internal readonly record struct TintedCell(Vector2I Cell, string BiomeId);

/// <summary>What the biome overlay draws for a map, and what it reports about the map's biomes.</summary>
internal sealed record BiomeOverlayDrawing(IReadOnlyList<TintedCell> Cells, IReadOnlyList<string> Report);

/// <summary>
/// Decides which cells of a map the biome overlay tints. A biome with no color in <see cref="Tints"/> gets no tint,
/// so its own ground art shows as it is: a magenta stand-in hid the shallow water of the water biome (#712).
/// </summary>
internal static class BiomeOverlayPlan
{
    /// <summary>The semi-transparent tint of each biome the overlay colors.</summary>
    internal static readonly IReadOnlyDictionary<string, Color> Tints = new Dictionary<string, Color>
    {
        { "plains", new Color(0.3f, 0.8f, 0.3f, 0.4f) },
        { "forest", new Color(0.1f, 0.5f, 0.1f, 0.4f) },
        { "desert", new Color(0.9f, 0.8f, 0.4f, 0.4f) },
        { "tundra", new Color(0.7f, 0.9f, 1.0f, 0.4f) },
        { "mountains", new Color(0.5f, 0.5f, 0.5f, 0.4f) },
        { "swamp", new Color(0.3f, 0.4f, 0.2f, 0.4f) }
    };

    internal static BiomeOverlayDrawing Plan(IGridMap map)
    {
        if (map.BiomeMap == null)
            return new BiomeOverlayDrawing([], ["[BIOME OVERLAY] No biome data available"]);

        var cells = new List<TintedCell>();
        var counts = new Dictionary<string, int>();
        for (var y = 0; y < map.Size.Y; y++)
        for (var x = 0; x < map.Size.X; x++)
        {
            var cell = new Vector2I(x, y);
            var biomeId = map.GetBiomeAt(cell);
            counts[biomeId] = counts.GetValueOrDefault(biomeId) + 1;
            if (Tints.ContainsKey(biomeId))
                cells.Add(new TintedCell(cell, biomeId));
        }

        return new BiomeOverlayDrawing(cells, ReportOf(counts, map.Size.X * map.Size.Y));
    }

    private static List<string> ReportOf(Dictionary<string, int> counts, int totalTiles)
    {
        var report = new List<string> { "[BIOME OVERLAY] Biome distribution from map data:" };
        foreach (var (biomeId, count) in counts)
        {
            var percentage = (float)count / totalTiles * 100;
            report.Add($"  {biomeId}: {count} tiles ({percentage:F1}%)");
        }

        return report;
    }
}
