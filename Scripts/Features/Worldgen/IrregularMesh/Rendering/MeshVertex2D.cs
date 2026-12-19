using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// One vertex of a flat triangle mesh that a plain planner computed and a node turns into an engine mesh.
/// A planner that draws no texture leaves <see cref="Uv"/> at zero, and one that draws no tint leaves
/// <see cref="Color"/> at its default.
/// </summary>
internal readonly record struct MeshVertex2D(Vector2 Position, Vector2 Uv, Color Color);
