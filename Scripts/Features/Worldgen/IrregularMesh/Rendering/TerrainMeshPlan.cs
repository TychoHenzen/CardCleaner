using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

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

/// <summary>
/// Picks each quad's atlas tile from its corner terrains and plans the textured triangles over the atlas.
/// </summary>
internal static class TerrainMeshPlan
{
    internal const int TileSize = 16;

    /// <summary>
    /// Plans the terrain mesh. A quad the resolver gives no tile is skipped. The data has no vertices when no quad got
    /// a tile, which the node reports as a failed build.
    /// </summary>
    internal static TerrainMeshData Build(IIrregularMesh mesh, ITransitionResolver resolver, Vector2 atlasSize)
    {
        var quadResolver = TerrainQuads.Create(resolver);
        var meshWriter = new TerrainQuadMeshWriter(atlasSize, TileSize);
        var vertices = new List<MeshVertex2D>();
        var terrainStats = new Dictionary<string, int>();
        var quadsRendered = 0;
        var quadsSkipped = 0;

        foreach (var quad in mesh.Quads)
        {
            var choice = quadResolver.Resolve(quad);
            if (choice == null)
            {
                quadsSkipped++;
                continue;
            }

            terrainStats[choice.Value.StatsKey] = terrainStats.GetValueOrDefault(choice.Value.StatsKey) + 1;
            meshWriter.AddQuad(vertices, quad.GetCornerPositions(), choice.Value.AtlasCoords);
            quadsRendered++;
        }

        return new TerrainMeshData(vertices, quadsRendered, quadsSkipped, terrainStats);
    }
}
