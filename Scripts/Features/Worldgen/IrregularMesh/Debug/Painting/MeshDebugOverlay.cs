using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// Plans the debug overlays of an irregular mesh, scaling mesh coordinates by the world scale: highlights, selection,
/// adjacency, wireframe, path, vertex markers and quad ids, in that drawing order.
/// </summary>
internal static class MeshDebugOverlay
{
    private static readonly Color SelectedOutline = new(0, 0.8f, 1, 1f);
    private static readonly Color QuadIdColor = new(1, 1, 1, 0.7f);

    internal static List<DrawCommand> Build(IIrregularMesh mesh, float worldScale, DebugOverlayOptions options)
    {
        var commands = new List<DrawCommand>();

        if (options.HighlightedCells != null)
            AddHighlightedCells(commands, mesh, worldScale, options.HighlightedCells, options.HighlightColor);

        if (options.SelectedCell is { } selected)
            AddSelectedCell(commands, mesh, worldScale, selected, options.SelectedColor);

        if (options.ShowAdjacency)
            AddAdjacency(commands, mesh, worldScale, options.AdjacencyColor);

        if (options.ShowWireframe)
            AddWireframe(commands, mesh, worldScale, options.WireframeColor);

        if (options.HighlightedPath != null)
            AddPath(commands, mesh, worldScale, options.HighlightedPath, options.PathColor);

        if (options.ShowVertexMarkers || options.ShowTerrainTypes)
            AddVertexMarkers(commands, mesh, worldScale, options.ShowTerrainTypes, options.VertexColor);

        if (options.ShowQuadIds)
            AddQuadIds(commands, mesh, worldScale);

        return commands;
    }

    private static void AddWireframe(List<DrawCommand> commands, IIrregularMesh mesh, float scale, Color color)
    {
        foreach (var quad in mesh.Quads)
        {
            var corners = quad.GetCornerPositions();
            if (corners.Length != 4) continue;

            for (var i = 0; i < 4; i++)
                commands.Add(new LineCommand(corners[i] * scale, corners[(i + 1) % 4] * scale, color, 1f));
        }
    }

    /// <summary>
    /// A circle per vertex, coloured by terrain type when requested.
    /// </summary>
    private static void AddVertexMarkers(
        List<DrawCommand> commands, IIrregularMesh mesh, float scale, bool colorByTerrain, Color markerColor)
    {
        foreach (var vertex in mesh.Vertices)
        {
            var color = colorByTerrain ? TerrainColor(vertex.TerrainType) : markerColor;
            commands.Add(new CircleCommand(vertex.Position * scale, 3f, color));
        }
    }

    private static void AddQuadIds(List<DrawCommand> commands, IIrregularMesh mesh, float scale)
    {
        foreach (var quad in mesh.Quads)
            commands.Add(new TextCommand(quad.Centroid * scale, quad.Id.ToString(), QuadIdColor));
    }

    private static void AddPath(
        List<DrawCommand> commands, IIrregularMesh mesh, float scale, IReadOnlyList<int> path, Color color)
    {
        if (path.Count < 2) return;

        for (var i = 0; i < path.Count - 1; i++)
        {
            var fromCell = path[i];
            var toCell = path[i + 1];

            if (fromCell >= mesh.Quads.Count || toCell >= mesh.Quads.Count) continue;

            var from = mesh.Quads[fromCell].Centroid * scale;
            var to = mesh.Quads[toCell].Centroid * scale;

            commands.Add(new LineCommand(from, to, color, 3f));
            commands.Add(new CircleCommand(from, 5f, color));
        }

        // Final point
        var lastCell = path[^1];
        if (lastCell < mesh.Quads.Count)
            commands.Add(new CircleCommand(mesh.Quads[lastCell].Centroid * scale, 7f, color));
    }

    private static void AddHighlightedCells(
        List<DrawCommand> commands, IIrregularMesh mesh, float scale, IEnumerable<int> cells, Color color)
    {
        foreach (var cellId in cells)
        {
            if (cellId >= mesh.Quads.Count) continue;
            if (ScaledCorners(mesh, scale, cellId) is { } corners)
                commands.Add(new PolygonCommand(corners, color));
        }
    }

    private static void AddSelectedCell(
        List<DrawCommand> commands, IIrregularMesh mesh, float scale, int cellId, Color fillColor)
    {
        if (cellId >= mesh.Quads.Count) return;
        if (ScaledCorners(mesh, scale, cellId) is not { } corners) return;

        commands.Add(new PolygonCommand(corners, fillColor));
        for (var i = 0; i < 4; i++)
            commands.Add(new LineCommand(corners[i], corners[(i + 1) % 4], SelectedOutline, 2f));
    }

    private static void AddAdjacency(List<DrawCommand> commands, IIrregularMesh mesh, float scale, Color color)
    {
        var drawnEdges = new HashSet<(int, int)>();

        foreach (var quad in mesh.Quads)
        {
            var fromCenter = quad.Centroid * scale;

            foreach (var adjId in quad.AdjacentQuadIds)
            {
                // Avoid drawing the same edge twice
                if (!drawnEdges.Add((Math.Min(quad.Id, adjId), Math.Max(quad.Id, adjId)))) continue;

                if (adjId >= mesh.Quads.Count) continue;
                commands.Add(new LineCommand(fromCenter, mesh.Quads[adjId].Centroid * scale, color, 1f));
            }
        }
    }

    /// <summary>
    /// The four scaled corner positions of the quad, or null if the quad is not a full quad.
    /// </summary>
    private static Vector2[]? ScaledCorners(IIrregularMesh mesh, float scale, int cellId)
    {
        var corners = mesh.Quads[cellId].GetCornerPositions();
        if (corners.Length != 4) return null;

        var scaled = new Vector2[4];
        for (var i = 0; i < 4; i++)
            scaled[i] = corners[i] * scale;

        return scaled;
    }

    internal static Color TerrainColor(int terrainType) => terrainType switch
    {
        0 => new Color(0.2f, 0.4f, 0.8f, 0.8f), // Water - blue
        1 => new Color(0.3f, 0.7f, 0.3f, 0.8f), // Grass - green
        2 => new Color(0.8f, 0.7f, 0.4f, 0.8f), // Sand - tan
        3 => new Color(0.5f, 0.5f, 0.5f, 0.8f), // Rock - gray
        4 => new Color(0.9f, 0.9f, 0.9f, 0.8f), // Snow - white
        5 => new Color(0.6f, 0.3f, 0.1f, 0.8f), // Dirt - brown
        _ => new Color(1f, 0f, 1f, 0.8f)        // Unknown - magenta
    };
}
