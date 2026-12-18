namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;

/// <summary>
/// A mesh the preview generated, with the lines it logs about it.
/// </summary>
internal sealed record PreviewMesh(IIrregularMesh Mesh, string GenerationText, string TerrainText);
