using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// The fog of war of one map as plain state: which cells are hidden, revealed (seen before) or visible now. The fog
/// sprites are drawn from it by <see cref="WorldMapFogManager"/>. Cell ids number the cells row by row.
/// </summary>
internal interface IFogGrid
{
    /// <summary>The number of cells in the map the fog covers.</summary>
    int CellCount { get; }

    IReadOnlySet<int> CurrentlyVisibleCells { get; }

    IReadOnlySet<int> SeenCells { get; }

    /// <summary>Covers a map of this many cells wide and high, every cell hidden.</summary>
    void Cover(int width, int height);

    /// <summary>Forgets every cell and covers no map.</summary>
    void Clear();

    /// <summary>The state of a cell, hidden for an id the map does not have.</summary>
    FogState GetState(int cellId);

    /// <summary>Makes every cell visible and returns the cells whose state changed.</summary>
    IReadOnlyCollection<int> RevealAll();

    /// <summary>Hides every cell again and returns the cells whose state changed.</summary>
    IReadOnlyCollection<int> HideAll();

    /// <summary>Takes the sets the game session computed and returns the cells whose state changed.</summary>
    IReadOnlyCollection<int> Apply(IReadOnlySet<int> seenCellIds, IReadOnlySet<int> visibleCellIds);
}
