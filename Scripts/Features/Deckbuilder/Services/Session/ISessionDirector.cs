using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

/// <summary>
/// The decisions of one game session, with no node in it: starting, advancing, pacing, seeding and resetting a
/// session, and map generation progress. The <see cref="GameSessionService"/> node holds it as its model. It asks
/// the node for the game timer and for deferred calls through the events below, and the node calls the methods
/// that answer them.
/// </summary>
internal interface ISessionDirector
{
    SessionState CurrentState { get; }

    /// <summary>The current map generation task, which tests await instead of polling with timeouts.</summary>
    Task? CurrentGenerationTask { get; }

    IGeneratedMap? CurrentGeneratedMap { get; }

    IMapData? CurrentMapData { get; }

    event Action<SessionState>? StateChanged;
    event Action<IGeneratedMap>? GeneratedMapReady;
    event Action<List<CardSignature>>? LootGenerated;
    event Action<Vector2>? PlayerMovedWorld;
    event Action<int>? EnemyDefeatedCell;
    event Action<IReadOnlySet<int>>? VisitedCellsUpdated;
    event Action<IReadOnlySet<int>, IReadOnlySet<int>>? VisibilityCellsUpdated;
    event Action<IReadOnlyList<int>, int?>? PathCellsUpdated;
    event Action<float>? ProgressUpdated;

    /// <summary>Raised with the seconds between two ticks of the game timer.</summary>
    event Action<float>? TimerWaitChanged;

    /// <summary>Raised when the game timer must run.</summary>
    event Action? TimerStartRequested;

    /// <summary>Raised when the game timer must stop.</summary>
    event Action? TimerStopRequested;

    /// <summary>Raised when <see cref="AdvanceSession"/> must run on the next idle frame.</summary>
    event Action? AdvanceRequested;

    /// <summary>Raised with a generation id when <see cref="AdvanceForGeneration"/> must run next frame.</summary>
    event Action<long>? GenerationAdvanceRequested;

    /// <summary>Raised when <see cref="ResetForNextSession"/> must run on the next idle frame.</summary>
    event Action? ResetForNextSessionRequested;

    void StartSession(
        List<CardSignature>? mapSeeds,
        List<CardSignature>? abilityCards,
        IMapGenerator mapGenerator,
        IVisibilityChecker? visibilityChecker);

    void AdvanceSession();

    /// <summary>Answers <see cref="GenerationAdvanceRequested"/>: starts the generation, or advances past it.</summary>
    void AdvanceForGeneration(long generationId);

    void ResetSession();

    /// <summary>Answers <see cref="ResetForNextSessionRequested"/>: waits for the next session's cards.</summary>
    void ResetForNextSession();

    void ReportStepShown();

    /// <summary>One tick of the game timer.</summary>
    void OnTimerTimeout();

    /// <summary>Cancels what is in flight, once the owner node is gone, so nothing reports from it any more.</summary>
    void Close();
}
