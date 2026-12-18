using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

/// <summary>
/// Starts, paces, seeds and resets one game session and reports its map generation progress. It names no node:
/// the timer and the deferred calls it needs leave it as events.
/// </summary>
internal sealed class SessionDirector : ISessionDirector
{
    private readonly GenerationTracker _generationTracker = new();
    private readonly ISessionWorld _world;
    private readonly MapGenerationCoordinator _generation;
    private readonly IExplorationSession _exploration;
    private readonly SessionFlow _flow;

    private List<CardSignature> _mapSeeds = new();
    private List<CardSignature> _abilityCards = new();
    private IMapGenerator? _mapGenerator;

    internal SessionDirector(
        ISessionFactory sessions,
        ICombatSystemFactory combat,
        ProgressHostFactory progressHosts)
    {
        _world = sessions.CreateWorld();
        _exploration = sessions.CreateExploration(_world);
        _generation = new MapGenerationCoordinator(_world, _generationTracker, progressHosts);
        _flow = new SessionFlow(_world, _exploration, combat);
        ForwardFlowEvents();
        ForwardGenerationEvents();
        ForwardExplorationEvents();
    }

    public SessionState CurrentState => _flow.State;

    public event Action<SessionState>? StateChanged;
    public event Action<IGeneratedMap>? GeneratedMapReady;
    public event Action<List<CardSignature>>? LootGenerated;
    public event Action<Vector2>? PlayerMovedWorld;
    public event Action<int>? EnemyDefeatedCell;
    public event Action<IReadOnlySet<int>>? VisitedCellsUpdated;
    public event Action<IReadOnlySet<int>, IReadOnlySet<int>>? VisibilityCellsUpdated;
    public event Action<IReadOnlyList<int>, int?>? PathCellsUpdated;
    public event Action<float>? ProgressUpdated;
    public event Action<float>? TimerWaitChanged;
    public event Action? TimerStartRequested;
    public event Action? TimerStopRequested;
    public event Action? AdvanceRequested;
    public event Action<long>? GenerationAdvanceRequested;
    public event Action? ResetForNextSessionRequested;

    public Task? CurrentGenerationTask => _generationTracker.CurrentTask;

    public IGeneratedMap? CurrentGeneratedMap => _world.GeneratedMap;

    public IMapData? CurrentMapData => _world.MapData;

    public void StartSession(
        List<CardSignature>? mapSeeds,
        List<CardSignature>? abilityCards,
        IMapGenerator mapGenerator,
        IVisibilityChecker? visibilityChecker)
    {
        ArgumentNullException.ThrowIfNull(mapGenerator);

        if (CurrentState != SessionState.WaitingForCards)
        {
            ILog.Error("Cannot start session - session already in progress");
            return;
        }

        if (mapSeeds is not { Count: > 0 } || abilityCards is not { Count: > 0 })
        {
            ILog.Error("Cannot start session with null or empty inputs");
            return;
        }

        _mapSeeds = new List<CardSignature>(mapSeeds);
        _abilityCards = new List<CardSignature>(abilityCards);
        _mapGenerator = mapGenerator;
        _exploration.VisibilityChecker = visibilityChecker;
        var generationId = _generationTracker.BeginPending();
        _flow.State = SessionState.GeneratingMap;

        ILog.Print(
            $"Started session with {_mapSeeds.Count} map seed(s) "
            + $"and {_abilityCards.Count} ability cards");

        // Start the game loop
        GenerationAdvanceRequested?.Invoke(generationId);
    }

    public void AdvanceSession()
    {
        switch (CurrentState)
        {
            case SessionState.GeneratingMap:
                GenerateMap();
                break;
            case SessionState.Exploring:
                _flow.StartExploration();
                break;
            case SessionState.InCombat:
                _flow.StartCombat(_abilityCards, _mapSeeds[0]);
                break;
            case SessionState.GeneratingLoot:
                _flow.GenerateLoot(_mapSeeds[0]);
                break;
            case SessionState.SessionComplete:
                ILog.Print("Session already complete");
                break;
            default:
                ILog.Error($"Cannot advance from state: {CurrentState}");
                break;
        }
    }

    public void AdvanceForGeneration(long generationId)
    {
        if (!_generation.IsCurrent(generationId))
            return;

        var generationTaskSource = _generationTracker.TakePending(generationId);
        if (generationTaskSource != null)
        {
            GenerateMap(generationTaskSource);
            return;
        }

        AdvanceSession();
    }

    public void ResetSession()
    {
        _generationTracker.Reset();
        _mapSeeds.Clear();
        _abilityCards.Clear();
        _mapGenerator = null;
        _exploration.VisibilityChecker = null;
        _flow.Reset();
        _flow.State = SessionState.WaitingForCards;
        ILog.Print("Session reset");
    }

    public void ResetForNextSession()
    {
        _flow.State = SessionState.WaitingForCards;
        ILog.Print("Ready for next session");
    }

    public void ReportStepShown() => _flow.ReportStepShown();

    public void OnTimerTimeout() => _flow.OnTimerTimeout();

    public void Close() => _generationTracker.Reset();

    private async void GenerateMap(TaskCompletionSource<bool>? generationTaskSource = null)
    {
        if (_mapGenerator is not { } generator)
        {
            const string message = "Cannot generate a map before a session has started";
            ILog.Error(message);
            generationTaskSource?.TrySetException(new InvalidOperationException(message));
            return;
        }

        var generationTask = _generation.GenerateAsync(_mapSeeds.ToArray(), generator);
        _generationTracker.CurrentTask = generationTask;
        try
        {
            await generationTask;
            generationTaskSource?.TrySetResult(true);
        }
        catch (Exception ex)
        {
            generationTaskSource?.TrySetException(ex);
            ILog.Error($"Map generation task failed: {ex.Message}");
        }
    }

    private void ForwardFlowEvents()
    {
        _flow.StateChanged += state => StateChanged?.Invoke(state);
        _flow.LootGenerated += loot => LootGenerated?.Invoke(loot);
        _flow.TimerWaitChanged += seconds => TimerWaitChanged?.Invoke(seconds);
        _flow.TimerStartRequested += () => TimerStartRequested?.Invoke();
        _flow.TimerStopRequested += () => TimerStopRequested?.Invoke();
        _flow.AdvanceRequested += () => AdvanceRequested?.Invoke();
        _flow.ResetForNextSessionRequested += () => ResetForNextSessionRequested?.Invoke();
    }

    private void ForwardGenerationEvents()
    {
        _generation.GeneratedMapReady += map => GeneratedMapReady?.Invoke(map);
        _generation.ProgressUpdated += value => ProgressUpdated?.Invoke(value);
        _generation.Succeeded += generationId =>
        {
            _flow.State = SessionState.Exploring;
            GenerationAdvanceRequested?.Invoke(generationId);
        };
        _generation.Abandoned += () => _flow.State = SessionState.WaitingForCards;
    }

    private void ForwardExplorationEvents()
    {
        _exploration.PlayerMovedWorld += position => PlayerMovedWorld?.Invoke(position);
        _exploration.EnemyDefeatedCell += cellId => EnemyDefeatedCell?.Invoke(cellId);
        _exploration.VisitedCellsUpdated += cells => VisitedCellsUpdated?.Invoke(cells);
        _exploration.VisibilityCellsUpdated += (seen, visible) => VisibilityCellsUpdated?.Invoke(seen, visible);
        _exploration.PathCellsUpdated += (path, target) => PathCellsUpdated?.Invoke(path, target);
    }
}
