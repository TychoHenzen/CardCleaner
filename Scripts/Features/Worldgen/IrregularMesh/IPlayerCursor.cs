using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Where the player stands on an irregular map and whether a step between cells is under way. It decides which moves
/// are allowed; the movement node animates them and reports back when they end.
/// </summary>
internal interface IPlayerCursor
{
    /// <summary>The map data the cursor reads cells from.</summary>
    IMapData MapData { get; }

    /// <summary>The cell the player stands in; during a step, the cell it left.</summary>
    int CurrentCellId { get; }

    /// <summary>Whether a step between two cells is under way.</summary>
    bool IsMoving { get; }

    /// <summary>The world position of a cell's centre.</summary>
    Vector2 CellCenter(int cellId);

    /// <summary>The cell at a world position, or null outside the map.</summary>
    int? CellAt(Vector2 worldPos);

    /// <summary>
    /// Whether the player can step to the cell now: no step is under way, and the cell is valid, passable and
    /// next to the current one.
    /// </summary>
    bool CanMoveTo(int targetCellId);

    /// <summary>Starts a step when <see cref="CanMoveTo"/> allows it; returns whether it started.</summary>
    bool TryBeginMove(int targetCellId);

    /// <summary>Ends the step under way with the player in the given cell.</summary>
    void CompleteMove(int cellId);

    /// <summary>
    /// Puts the player in the cell at once and ends any step. Returns null for a cell that is not on the map, else
    /// whether the player entered a different cell.
    /// </summary>
    bool? Teleport(int cellId);

    /// <summary>Ends the step under way without moving the player.</summary>
    void CancelMove();
}
