using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>A line of the given width.</summary>
internal sealed record LineCommand(Vector2 From, Vector2 To, Color Color, float Width) : DrawCommand(Color);
