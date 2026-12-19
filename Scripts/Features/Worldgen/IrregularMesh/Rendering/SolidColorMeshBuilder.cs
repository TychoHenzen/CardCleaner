using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// Plans a flat-coloured debug mesh where each quad is tinted by how many corners are filled.
/// </summary>
internal static class SolidColorMeshBuilder
{
    internal static List<MeshVertex2D> Build(IIrregularMesh mesh)
    {
        var vertices = new List<MeshVertex2D>();

        foreach (var quad in mesh.Quads)
        {
            var corners = quad.GetCornerPositions();
            if (corners.Length != 4)
                continue;

            var color = GetBitmaskColor(quad.ComputeCorner16Bitmask());

            // Triangle 1: SW, SE, NE. Triangle 2: SW, NE, NW.
            foreach (var index in new[] { 0, 1, 2, 0, 2, 3 })
                vertices.Add(new MeshVertex2D(corners[index], default, color));
        }

        return vertices;
    }

    internal static Color GetBitmaskColor(int bitmask)
    {
        int filledCount = 0;
        for (int i = 0; i < 4; i++)
        {
            if ((bitmask & (1 << i)) != 0)
                filledCount++;
        }

        return filledCount switch
        {
            0 => new Color(0.91f, 0.86f, 0.77f), // Empty - sand/dirt
            1 => new Color(0.49f, 0.70f, 0.26f), // One corner - light grass
            2 => new Color(0.33f, 0.55f, 0.18f), // Two corners - medium grass
            3 => new Color(0.20f, 0.41f, 0.12f), // Three corners - darker grass
            4 => new Color(0.18f, 0.31f, 0.09f), // Full - dark grass
            _ => Colors.Magenta
        };
    }
}
