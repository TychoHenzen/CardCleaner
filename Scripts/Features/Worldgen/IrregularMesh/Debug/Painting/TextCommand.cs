using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>Text centred on a position; the painter skips it when the engine has no font.</summary>
internal sealed record TextCommand(Vector2 Position, string Text, Color Color) : DrawCommand(Color);
