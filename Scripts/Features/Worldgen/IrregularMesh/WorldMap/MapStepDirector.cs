using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// The plain <see cref="IMapStepDirector"/>, built by <see cref="MapStepDirectors"/>.
/// </summary>
internal sealed class MapStepDirector : IMapStepDirector
{
    private readonly Func<bool> _ownsSession;

    private IMapData? _mapData;
    private IPlayerCursor? _cursor;
    private bool _hasFog;

    // The move that animates now: reported shown when its animation ends, or at once when a later move arrives first.
    // Its visibility arrives while it animates and is shown when the player arrives.
    private (int Cell, Vector2 WorldPos)? _animatingStep;
    private (HashSet<int> Seen, HashSet<int> Visible)? _pendingVisibility;

    // ownsSession tells whether the screen still owns the running session; fog updates wait while it does not.
    internal MapStepDirector(Func<bool> ownsSession)
    {
        _ownsSession = ownsSession;
    }

    public event Action<int>? MoveRequested;
    public event Action<int>? TeleportRequested;
    public event Action<Vector2>? PlayerPlaced;
    public event Action<IReadOnlySet<int>, IReadOnlySet<int>>? FogUpdateRequested;
    public event Action<int>? EnemyRemoveRequested;
    public event Action<int, Vector2>? StepShown;
    public event Action? StepReported;

    public void Open(IMapData mapData, IPlayerCursor? cursor, bool hasFog)
    {
        Close();
        _mapData = mapData;
        _cursor = cursor;
        _hasFog = hasFog;
    }

    public void Close()
    {
        _mapData = null;
        _cursor = null;
        _hasFog = false;
        _animatingStep = null;
        _pendingVisibility = null;
    }

    public void ReleaseSession() => _pendingVisibility = null;

    /// <summary>
    /// Animates the player to the cell the session moved it to, and reports the move shown when the player arrives. A
    /// move to a cell that is not next to the player is shown at once, and a move that arrives while the last one
    /// still animates first ends that animation.
    /// </summary>
    public void PlayerMoved(Vector2 worldPos)
    {
        if (_animatingStep is { } previous)
        {
            TeleportRequested?.Invoke(previous.Cell);
            FinishStep(previous.Cell, previous.WorldPos);
        }

        var cellId = _mapData?.GetCellAtPosition(worldPos);
        if (_cursor == null || cellId is not { } cell)
        {
            StepReported?.Invoke();
            return;
        }

        if (_cursor.CanMoveTo(cell))
        {
            _animatingStep = (cell, worldPos);
            MoveRequested?.Invoke(cell);
            return;
        }

        TeleportRequested?.Invoke(cell);
        FinishStep(cell, worldPos);
    }

    public void MovementCompleted(int cellId)
    {
        if (_animatingStep is { } step && step.Cell == cellId)
            FinishStep(step.Cell, step.WorldPos);
    }

    public void PositionUpdated(Vector2 worldPos) => PlayerPlaced?.Invoke(worldPos);

    public void VisibilityUpdated(IReadOnlySet<int> seenCells, IReadOnlySet<int> visibleCells)
    {
        if (!_hasFog) return;

        _pendingVisibility = (new HashSet<int>(seenCells), new HashSet<int>(visibleCells));
        if (_animatingStep == null)
            ApplyPendingVisibility();
    }

    public void EnemyDefeated(int cellId)
    {
        if (_mapData == null) return;

        EnemyRemoveRequested?.Invoke(cellId);
        if (_animatingStep == null && _cursor != null)
        {
            TeleportRequested?.Invoke(cellId);
            PlacePlayer(cellId);
        }
    }

    private void FinishStep(int cellId, Vector2 worldPos)
    {
        _animatingStep = null;
        PlacePlayer(cellId);
        ApplyPendingVisibility();
        StepShown?.Invoke(cellId, worldPos);

        StepReported?.Invoke();
    }

    private void ApplyPendingVisibility()
    {
        if (_pendingVisibility is not { } update || !_ownsSession()) return;

        _pendingVisibility = null;
        FogUpdateRequested?.Invoke(update.Seen, update.Visible);
    }

    private void PlacePlayer(int cellId)
    {
        if (_mapData != null)
            PlayerPlaced?.Invoke(_mapData.GetCellCenter(cellId));
    }
}
