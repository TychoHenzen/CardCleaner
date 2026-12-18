using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// Draws a planned list of debug commands onto a canvas item.
/// </summary>
internal static class MeshDebugPainter
{
    private const int TextSize = 10;

    internal static void Paint(CanvasItem canvas, IEnumerable<DrawCommand> commands)
    {
        foreach (var command in commands)
        {
            switch (command)
            {
                case LineCommand line:
                    canvas.DrawLine(line.From, line.To, line.Color, line.Width);
                    break;
                case CircleCommand circle:
                    canvas.DrawCircle(circle.Center, circle.Radius, circle.Color);
                    break;
                case PolygonCommand polygon:
                    canvas.DrawColoredPolygon(polygon.Points, polygon.Color);
                    break;
                case TextCommand text when ThemeDB.FallbackFont is { } font:
                    canvas.DrawString(font, text.Position, text.Text, HorizontalAlignment.Center, -1, TextSize,
                        text.Color);
                    break;
            }
        }
    }
}
