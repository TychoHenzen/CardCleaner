using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// The plain <see cref="IPlayerCursor"/>, built by <see cref="PlayerCursors"/>.
/// </summary>
internal sealed class PlayerCursor : IPlayerCursor
{
    internal PlayerCursor(IMapData mapData, int startCellId)
    {
        MapData = mapData;
        CurrentCellId = startCellId;
    }

    public IMapData MapData { get; }

    public int CurrentCellId { get; private set; }

    public bool IsMoving { get; private set; }

    public Vector2 CellCenter(int cellId) => MapData.GetCellCenter(cellId);

    public int? CellAt(Vector2 worldPos) => MapData.GetCellAtPosition(worldPos);

    public bool CanMoveTo(int targetCellId) =>
        !IsMoving
        && MapData.IsValidCell(targetCellId)
        && MapData.IsPassable(targetCellId)
        && MapData.GetAdjacentCells(CurrentCellId).Contains(targetCellId);

    public bool TryBeginMove(int targetCellId)
    {
        if (!CanMoveTo(targetCellId))
            return false;

        IsMoving = true;
        return true;
    }

    public void CompleteMove(int cellId)
    {
        CurrentCellId = cellId;
        IsMoving = false;
    }

    public bool? Teleport(int cellId)
    {
        if (!MapData.IsValidCell(cellId))
            return null;

        IsMoving = false;
        var entered = CurrentCellId != cellId;
        CurrentCellId = cellId;
        return entered;
    }

    public void CancelMove() => IsMoving = false;
}
