using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;

/// <summary>
/// The vertices of the terrain mesh of one irregular mesh, with how many quads got a tile and how many did not.
/// </summary>
internal sealed record TerrainMeshData(
    IReadOnlyList<MeshVertex2D> Vertices,
    int QuadsRendered,
    int QuadsSkipped,
    IReadOnlyDictionary<string, int> TerrainStats)
{
    /// <summary>The terrain counts as one log line, or null when no quad got a tile.</summary>
    internal string? VarietyText => TerrainStats.Count == 0
        ? null
        : "Terrain variety: " + string.Join(", ", TerrainStats.Select(kv => $"{kv.Key}={kv.Value}"));

    internal string SummaryText => $"Built mesh: {QuadsRendered} quads rendered, {QuadsSkipped} skipped";
}
