using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Controls smooth visual movement between quad centroids on an irregular mesh.
/// Provides position tracking using quad IDs and handles movement animation.
/// </summary>
public partial class IrregularMeshMovementController : Node2D
{
    private IPlayerCursor? _cursor;
    private Tween? _movementTween;

    /// <summary>
    /// Duration of movement animation between quads in seconds.
    /// </summary>
    [Export]
    public float MoveDuration { get; set; } = 0.15f;

    /// <summary>
    /// Easing type for movement animation.
    /// </summary>
    [Export]
    public Tween.TransitionType TransitionType { get; set; } = Tween.TransitionType.Sine;

    /// <summary>
    /// Easing mode for movement animation.
    /// </summary>
    [Export]
    public Tween.EaseType EaseType { get; set; } = Tween.EaseType.InOut;

    /// <summary>
    /// The plain cursor that decides which moves are allowed; null before <see cref="Initialize"/>.
    /// </summary>
    internal IPlayerCursor? Cursor => _cursor;

    /// <summary>
    /// The current cell (quad) ID.
    /// </summary>
    public int CurrentCellId => _cursor?.CurrentCellId ?? 0;

    /// <summary>
    /// The current world position (center of current quad).
    /// </summary>
    public Vector2 CurrentWorldPosition => _cursor?.CellCenter(_cursor.CurrentCellId) ?? Position;

    /// <summary>
    /// Whether movement animation is in progress.
    /// </summary>
    public bool IsMoving => _cursor?.IsMoving ?? false;

    /// <summary>
    /// Raised when movement to a new cell begins.
    /// Parameters: (fromCellId, toCellId, fromWorldPos, toWorldPos)
    /// </summary>
    public event Action<int, int, Vector2, Vector2>? MovementStarted;

    /// <summary>
    /// Raised when movement to a new cell completes.
    /// Parameters: (newCellId, worldPos)
    /// </summary>
    public event Action<int, Vector2>? MovementCompleted;

    /// <summary>
    /// Raised when a cell is entered (after movement completes).
    /// Parameters: (cellId)
    /// </summary>
    public event Action<int>? CellEntered;

    /// <summary>
    /// Raised when position updates during movement (for smooth tracking).
    /// Parameters: (worldPos)
    /// </summary>
    public event Action<Vector2>? PositionUpdated;

    /// <summary>
    /// Initialize the controller with map data and starting cell.
    /// </summary>
    /// <param name="mapData">The map data for position lookups.</param>
    /// <param name="startCellId">The starting cell ID.</param>
    public void Initialize(IMapData mapData, int startCellId)
    {
        _cursor = PlayerCursors.Create(mapData, startCellId);
        Position = _cursor.CellCenter(startCellId);
    }

    /// <summary>
    /// Instantly teleport to a cell without animation.
    /// </summary>
    /// <param name="cellId">The cell ID to teleport to.</param>
    public void TeleportToCell(int cellId)
    {
        if (_cursor?.Teleport(cellId) is not { } enteredNewCell)
            return;

        KillTween();
        Position = _cursor.CellCenter(cellId);

        if (enteredNewCell)
            CellEntered?.Invoke(cellId);

        PositionUpdated?.Invoke(Position);
    }

    /// <summary>
    /// Move to an adjacent cell with smooth animation.
    /// </summary>
    /// <param name="targetCellId">The target cell ID (must be adjacent and passable).</param>
    /// <returns>True if movement started, false if invalid target.</returns>
    public bool MoveToCell(int targetCellId)
    {
        if (_cursor == null || !_cursor.TryBeginMove(targetCellId))
            return false;

        StartMovement(targetCellId);
        return true;
    }

    /// <summary>
    /// Cancel any ongoing movement and snap to current position.
    /// </summary>
    public void CancelMovement()
    {
        KillTween();
        _cursor?.CancelMove();
    }

    private void KillTween()
    {
        if (_movementTween != null && _movementTween.IsValid())
            _movementTween.Kill();
        _movementTween = null;
    }

    /// <summary>
    /// Get the world position for a cell ID.
    /// </summary>
    public Vector2 GetCellWorldPosition(int cellId)
    {
        return _cursor?.CellCenter(cellId) ?? Vector2.Zero;
    }

    /// <summary>
    /// Find the cell at a world position.
    /// </summary>
    public int? GetCellAtPosition(Vector2 worldPos)
    {
        return _cursor?.CellAt(worldPos);
    }

    public override void _Process(double delta)
    {
        if (IsMoving)
            PositionUpdated?.Invoke(Position);
    }

    private void StartMovement(int targetCellId)
    {
        if (_cursor == null)
            return;

        var fromPos = Position;
        var toPos = _cursor.CellCenter(targetCellId);
        var fromCellId = _cursor.CurrentCellId;

        MovementStarted?.Invoke(fromCellId, targetCellId, fromPos, toPos);

        // Create movement tween
        _movementTween = CreateTween();
        _movementTween.SetTrans(TransitionType);
        _movementTween.SetEase(EaseType);

        _movementTween.TweenProperty(this, "position", toPos, MoveDuration);
        _movementTween.TweenCallback(Callable.From(() => OnMovementComplete(targetCellId, toPos)));
    }

    private void OnMovementComplete(int newCellId, Vector2 newPos)
    {
        _cursor?.CompleteMove(newCellId);
        _movementTween = null;

        Position = newPos; // Ensure exact position
        MovementCompleted?.Invoke(newCellId, newPos);
        CellEntered?.Invoke(newCellId);
        PositionUpdated?.Invoke(newPos);
    }
}
