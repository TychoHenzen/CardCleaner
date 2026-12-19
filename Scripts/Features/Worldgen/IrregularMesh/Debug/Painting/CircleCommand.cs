using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>A filled circle.</summary>
internal sealed record CircleCommand(Vector2 Center, float Radius, Color Color) : DrawCommand(Color);
