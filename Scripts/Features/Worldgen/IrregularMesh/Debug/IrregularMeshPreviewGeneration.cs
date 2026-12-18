using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// A mesh the preview generated, with the lines it logs about it.
/// </summary>
internal sealed record PreviewMesh(IIrregularMesh Mesh, string GenerationText, string TerrainText);

/// <summary>
/// Generates the preview's mesh from its inspector values and scatters the terrain islands over it.
/// </summary>
internal static class IrregularMeshPreviewGeneration
{
    internal static PreviewMesh Generate(
        int rings, float hexRadius, float mergeProbability, int relaxationIterations, int seed, int islandCount)
    {
        var config = new MeshGenerator.GenerationConfig
        {
            Rings = rings,
            HexRadius = hexRadius,
            MergeProbability = mergeProbability,
            RelaxationIterations = relaxationIterations,
            Seed = seed
        };

        var mesh = MeshGenerator.Generate(config);
        var filledCount = IslandTerrainAssigner.Assign(mesh, seed, islandCount);

        return new PreviewMesh(
            mesh,
            $"Generating mesh: rings={rings}, hexRadius={hexRadius}, merge={mergeProbability:F2}, " +
            $"relax={relaxationIterations}, seed={seed}",
            $"Terrain assigned: {filledCount}/{mesh.Vertices.Count} vertices filled");
    }
}
