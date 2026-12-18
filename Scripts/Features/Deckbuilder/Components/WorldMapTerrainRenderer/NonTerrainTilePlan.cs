using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the decoration, structure or effect layer, and the atlas tile it shows.</summary>
internal readonly record struct NonTerrainCell(TileLayer Layer, Vector2I Cell, int SourceId, Vector2I AtlasCoords);

/// <summary>
/// What the non-terrain layers draw for a map, and the line to log about it (null when nothing was drawn).
/// </summary>
internal sealed record NonTerrainDrawing(IReadOnlyList<NonTerrainCell> Cells, string? Report);

/// <summary>
/// Decides what the decoration, structure and effect layers show for a map. A tile that spans several cells covers
/// them all, cut off at the map's edge. A tile of a layer that does not exist is not drawn.
/// </summary>
internal static class NonTerrainTilePlan
{
    internal static NonTerrainDrawing Plan(IGridMap map, TileRenderInfoResolver tiles, Func<TileLayer, bool> hasLayer)
    {
        var cells = new List<NonTerrainCell>();
        var counts = new Dictionary<TileLayer, int>();

        for (var y = 0; y < map.Size.Y; y++)
        for (var x = 0; x < map.Size.X; x++)
        {
            var position = new Vector2I(x, y);
            var info = tiles.ResolveFull(map.GetTileId(position));
            if (info.Layer is not (TileLayer.Decoration or TileLayer.Structure or TileLayer.Effects)
                || !hasLayer(info.Layer))
                continue;

            AddCoveredCells(cells, map.Size, position, info);
            counts[info.Layer] = counts.GetValueOrDefault(info.Layer) + 1;
        }

        return new NonTerrainDrawing(cells, ReportOf(counts));
    }

    private static void AddCoveredCells(
        List<NonTerrainCell> cells, Vector2I mapSize, Vector2I position, TileRenderInfo info)
    {
        for (var dy = 0; dy < info.Size.Y; dy++)
        for (var dx = 0; dx < info.Size.X; dx++)
        {
            var cell = new Vector2I(position.X + dx, position.Y + dy);
            if (cell.X >= mapSize.X || cell.Y >= mapSize.Y)
                continue;

            cells.Add(new NonTerrainCell(
                info.Layer, cell, info.SourceId, new Vector2I(info.AtlasCoords.X + dx, info.AtlasCoords.Y + dy)));
        }
    }

    private static string? ReportOf(Dictionary<TileLayer, int> counts)
    {
        var structures = counts.GetValueOrDefault(TileLayer.Structure);
        var decorations = counts.GetValueOrDefault(TileLayer.Decoration);
        var effects = counts.GetValueOrDefault(TileLayer.Effects);
        if (structures + decorations + effects == 0)
            return null;

        return $"[NON-TERRAIN] Rendered {structures} structures, {decorations} decorations, {effects} effects";
    }
}
