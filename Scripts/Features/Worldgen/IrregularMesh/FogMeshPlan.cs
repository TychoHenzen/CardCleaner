using CardCleaner.Scripts.Core.Interfaces;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Plans the fog overlay of an irregular mesh: a semi-transparent quad over each hidden or revealed cell, with the
/// alpha of each corner averaged over the cells that share it when edges are smooth.
/// </summary>
internal static class FogMeshPlan
{
    /// <summary>
    /// Returns the overlay's triangles in world space (corner times <paramref name="scale"/> plus
    /// <paramref name="offset"/>), each vertex tinted. A visible cell, and a cell whose colour is transparent, draw
    /// nothing unless the edges are smooth.
    /// </summary>
    internal static List<MeshVertex2D> Build(
        IIrregularMesh mesh, IrregularMeshFogOfWar fogOfWar, FogPalette palette,
        float scale, Vector2 offset, bool smoothEdges)
    {
        var vertices = new List<MeshVertex2D>();
        var context = new FogContext(fogOfWar, palette, scale, offset, smoothEdges);

        foreach (var quad in mesh.Quads)
        {
            var fogState = fogOfWar.GetFogState(quad.Id);

            // Skip fully visible cells (no fog to render)
            if (fogState == FogState.Visible && !smoothEdges)
                continue;

            var color = palette.ColorOf(fogState);

            // Skip fully transparent fog
            if (color.A < 0.01f && !smoothEdges)
                continue;

            AddQuad(vertices, quad, color, context);
        }

        return vertices;
    }

    private static void AddQuad(List<MeshVertex2D> vertices, IMeshQuad quad, Color baseColor, FogContext context)
    {
        var corners = quad.GetCornerPositions();
        if (corners.Length != 4)
            return;

        var worldCorners = new Vector2[4];
        for (var i = 0; i < 4; i++)
            worldCorners[i] = corners[i] * context.Scale + context.Offset;

        // Per-vertex colours follow the adjacent quads' states when smooth, else one uniform colour per quad
        var colors = context.SmoothEdges
            ? SmoothVertexColors(quad, baseColor, context.FogOfWar, context.Palette)
            : new[] { baseColor, baseColor, baseColor, baseColor };

        // Two triangles (CCW winding): corners 0, 1, 2 and corners 0, 2, 3
        foreach (var index in new[] { 0, 1, 2, 0, 2, 3 })
            vertices.Add(new MeshVertex2D(worldCorners[index], default, colors[index]));
    }

    private static Color[] SmoothVertexColors(
        IMeshQuad quad, Color baseColor, IrregularMeshFogOfWar fogOfWar, FogPalette palette)
    {
        var colors = new Color[4];
        var sortedCorners = quad.GetSortedCorners();

        for (var i = 0; i < 4; i++)
        {
            // Average fog state from all adjacent quads
            var totalAlpha = 0f;
            var count = 0;

            foreach (var adjQuadId in sortedCorners[i].AdjacentQuadIds)
            {
                totalAlpha += palette.AlphaOf(fogOfWar.GetFogState(adjQuadId));
                count++;
            }

            var avgAlpha = count > 0 ? totalAlpha / count : baseColor.A;
            colors[i] = new Color(baseColor.R, baseColor.G, baseColor.B, avgAlpha);
        }

        return colors;
    }

    private readonly record struct FogContext(
        IrregularMeshFogOfWar FogOfWar, FogPalette Palette, float Scale, Vector2 Offset, bool SmoothEdges);
}
