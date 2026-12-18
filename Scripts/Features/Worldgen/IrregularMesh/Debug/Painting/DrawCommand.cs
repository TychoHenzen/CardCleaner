using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// One thing a debug overlay draws, in the order it is drawn. A plain planner lists them and
/// <see cref="MeshDebugPainter"/> draws the list onto a canvas.
/// </summary>
internal abstract record DrawCommand(Color Color);
