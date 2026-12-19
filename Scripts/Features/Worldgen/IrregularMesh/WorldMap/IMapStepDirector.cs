using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// Decides how the irregular screen shows each move of a session: the player steps from cell to cell, fog updates wait
/// until the player arrives, and every move the session reports is reported shown exactly once. It touches no node:
/// it raises requests that the screen's presenter applies, and the presenter reports back what the nodes did.
/// </summary>
internal interface IMapStepDirector
{
    /// <summary>The player must step to the cell with the movement animation.</summary>
    event Action<int>? MoveRequested;

    /// <summary>The player must jump to the cell at once, ending any step.</summary>
    event Action<int>? TeleportRequested;

    /// <summary>The player sprite must sit at the world position.</summary>
    event Action<Vector2>? PlayerPlaced;

    /// <summary>The fog must take the seen and the currently visible cells.</summary>
    event Action<IReadOnlySet<int>, IReadOnlySet<int>>? FogUpdateRequested;

    /// <summary>The enemy on the cell must go.</summary>
    event Action<int>? EnemyRemoveRequested;

    /// <summary>A move shows now: its cell and world position.</summary>
    event Action<int, Vector2>? StepShown;

    /// <summary>The session must be told that a move of its own is shown, once for each move it reported.</summary>
    event Action? StepReported;

    /// <summary>
    /// Starts directing a view: the map data, the cursor of the movement animation (null when the screen has no
    /// viewport, so players only appear) and whether the view has fog.
    /// </summary>
    void Open(IMapData mapData, IPlayerCursor? cursor, bool hasFog);

    /// <summary>Stops directing and drops any move or visibility update still waiting.</summary>
    void Close();

    /// <summary>The session moved the player to a world position.</summary>
    void PlayerMoved(Vector2 worldPos);

    /// <summary>The movement animation reports the player arrived in a cell.</summary>
    void MovementCompleted(int cellId);

    /// <summary>The movement animation reports the player's position while it steps.</summary>
    void PositionUpdated(Vector2 worldPos);

    /// <summary>The session reports the seen and the visible cells.</summary>
    void VisibilityUpdated(IReadOnlySet<int> seenCells, IReadOnlySet<int> visibleCells);

    /// <summary>The session defeated the enemy in the cell and put the player there.</summary>
    void EnemyDefeated(int cellId);

    /// <summary>The screen no longer owns the session: visibility waiting for an animation is dropped.</summary>
    void ReleaseSession();
}
