using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// One thing a debug overlay draws, in the order it is drawn. A plain planner lists them and
/// <see cref="MeshDebugPainter"/> draws the list onto a canvas.
/// </summary>
internal abstract record DrawCommand(Color Color);

internal sealed record LineCommand(Vector2 From, Vector2 To, Color Color, float Width) : DrawCommand(Color);

internal sealed record CircleCommand(Vector2 Center, float Radius, Color Color) : DrawCommand(Color);

internal sealed record PolygonCommand(Vector2[] Points, Color Color) : DrawCommand(Color);

/// <summary>Text centred on a position; the painter skips it when the engine has no font.</summary>
internal sealed record TextCommand(Vector2 Position, string Text, Color Color) : DrawCommand(Color);
