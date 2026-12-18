using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>A filled polygon.</summary>
internal sealed record PolygonCommand(Vector2[] Points, Color Color) : DrawCommand(Color);
