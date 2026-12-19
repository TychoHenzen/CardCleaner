using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Builds the plain <see cref="IPlayerCursor"/>, so the nodes that hold one never name its class.
/// </summary>
internal static class PlayerCursors
{
    internal static IPlayerCursor Create(IMapData mapData, int startCellId) => new PlayerCursor(mapData, startCellId);
}
