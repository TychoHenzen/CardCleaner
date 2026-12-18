using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// What the terrain layer draws for a map, and the lines to log about it. A map without terrain data has none.
/// </summary>
internal sealed record TerrainDrawing(
    bool HasTerrain, IReadOnlyList<TerrainCell> Cells, IReadOnlyList<string> Report);
