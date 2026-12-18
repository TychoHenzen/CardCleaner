using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Decisions about the enemy markers of a map, which the markers' nodes keep in the order of their cells.
/// </summary>
internal static class EnemyMarkers
{
    /// <summary>The position in the list of the marker on the cell, or -1 when the cell has none.</summary>
    internal static int IndexOf(IReadOnlyList<int> markerCells, int cellId)
    {
        for (var i = 0; i < markerCells.Count; i++)
        {
            if (markerCells[i] == cellId)
                return i;
        }

        return -1;
    }

    /// <summary>Which markers show: only those whose cell is in sight, so none draws above the fog.</summary>
    internal static bool[] Visibility(IReadOnlyList<int> markerCells, IrregularMeshFogOfWar fogOfWar)
    {
        var visible = new bool[markerCells.Count];
        for (var i = 0; i < visible.Length; i++)
            visible[i] = fogOfWar.IsVisible(markerCells[i]);
        return visible;
    }
}
