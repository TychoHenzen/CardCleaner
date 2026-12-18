using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// What the mesh debug overlay shows: which layers are on, their colours, and the path, cells and selected cell it
/// highlights.
/// </summary>
internal sealed record DebugOverlayOptions
{
    internal bool ShowWireframe { get; init; } = true;
    internal bool ShowVertexMarkers { get; init; }
    internal bool ShowQuadIds { get; init; }
    internal bool ShowTerrainTypes { get; init; }
    internal bool ShowAdjacency { get; init; }
    internal Color WireframeColor { get; init; } = new(1, 1, 1, 0.3f);
    internal Color VertexColor { get; init; } = new(1, 0.5f, 0, 0.8f);
    internal Color PathColor { get; init; } = new(0, 1, 0, 0.8f);
    internal Color HighlightColor { get; init; } = new(1, 1, 0, 0.4f);
    internal Color SelectedColor { get; init; } = new(0, 0.8f, 1, 0.6f);
    internal Color AdjacencyColor { get; init; } = new(0.5f, 0.5f, 1, 0.3f);
    internal IReadOnlyList<int>? HighlightedPath { get; init; }
    internal IEnumerable<int>? HighlightedCells { get; init; }
    internal int? SelectedCell { get; init; }
}
