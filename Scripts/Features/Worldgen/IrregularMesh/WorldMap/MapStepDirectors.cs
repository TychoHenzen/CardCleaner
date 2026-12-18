using System;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// Builds the plain <see cref="IMapStepDirector"/>, so the presenter that holds one never names its class.
/// </summary>
internal static class MapStepDirectors
{
    internal static IMapStepDirector Create(Func<bool> ownsSession) => new MapStepDirector(ownsSession);
}
