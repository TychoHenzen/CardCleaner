namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// What building one world map view includes: the player start cell, and whether it gets enemy sprites with a
/// movement animation (only with a viewport) and a fog of war.
/// </summary>
internal readonly record struct WorldMapBuildPlan(int StartCell, bool BuildsViewportParts, bool BuildsFog)
{
    /// <summary>
    /// Plans the build. The start cell is the generator's, or cell 0 when the generator placed none.
    /// </summary>
    internal static WorldMapBuildPlan For(int? generatedStartCell, bool hasViewport, bool fogOfWarEnabled) =>
        new(generatedStartCell ?? 0, hasViewport, fogOfWarEnabled);
}
