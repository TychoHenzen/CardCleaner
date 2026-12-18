using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;
using Godot;
using Timer = Godot.Timer;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services;

/// <summary>
/// The node of the game session. The session's decisions live in its director (<see cref="ISessionDirector"/>); the
/// node builds it, forwards its events, runs the game timer it asks for and makes the deferred calls it asks for.
/// </summary>
[Service(typeof(IGameSessionService))]
public partial class GameSessionService : Node, IGameSessionService, IDependent
{
    private readonly Timer _gameTimer = new();
    private ISessionDirector? _director;
    private bool _injected;

    public GameSessionService()
    {
        AddChild(_gameTimer);
    }

    /// <summary>
    /// Builds the session's director from the factories the container registers, once both are registered. A node
    /// of the main scene is injected before the root composes, so the factories arrive through callbacks. A later
    /// injection (reparent) keeps the live session.
    /// </summary>
    public void Inject(IServiceResolver services)
    {
        if (_director != null || _injected)
            return;

        _injected = true;
        services.Get<ISessionFactory>(sessions =>
            services.Get<ICombatSystemFactory>(combat => Compose(sessions, combat)));
    }

    private void Compose(ISessionFactory sessions, ICombatSystemFactory combat)
    {
        var director = SessionDirectors.Create(sessions, combat, GenerationProgressBinding.HostUnder(this));
        director.StateChanged += state => StateChanged?.Invoke(state);
        director.GeneratedMapReady += map => GeneratedMapReady?.Invoke(map);
        director.LootGenerated += loot => LootGenerated?.Invoke(loot);
        director.PlayerMovedWorld += position => PlayerMovedWorld?.Invoke(position);
        director.EnemyDefeatedCell += cellId => EnemyDefeatedCell?.Invoke(cellId);
        director.VisitedCellsUpdated += cells => VisitedCellsUpdated?.Invoke(cells);
        director.VisibilityCellsUpdated += (seen, visible) => VisibilityCellsUpdated?.Invoke(seen, visible);
        director.PathCellsUpdated += (path, target) => PathCellsUpdated?.Invoke(path, target);
        director.ProgressUpdated += value => ProgressUpdated?.Invoke(value);
        director.TimerWaitChanged += seconds => _gameTimer.WaitTime = seconds;
        director.TimerStartRequested += () => _gameTimer.Start();
        director.TimerStopRequested += () => _gameTimer.Stop();
        director.AdvanceRequested += () => CallDeferred(MethodName.AdvanceSession);
        director.GenerationAdvanceRequested += id => CallDeferred(MethodName.AdvanceSessionForGeneration, id);
        director.ResetForNextSessionRequested += () => CallDeferred(MethodName.ResetForNextSession);
        _gameTimer.Timeout += director.OnTimerTimeout;
        _director = director;
    }

    public SessionState CurrentState => _director?.CurrentState ?? SessionState.WaitingForCards;

    public event Action<SessionState>? StateChanged;
    public event Action<IGeneratedMap>? GeneratedMapReady;
    public event Action<List<CardSignature>>? LootGenerated;
    public event Action<Vector2>? PlayerMovedWorld;
    public event Action<int>? EnemyDefeatedCell;
    public event Action<IReadOnlySet<int>>? VisitedCellsUpdated;
    public event Action<IReadOnlySet<int>, IReadOnlySet<int>>? VisibilityCellsUpdated;
    public event Action<IReadOnlyList<int>, int?>? PathCellsUpdated;
    public event Action<float>? ProgressUpdated;

    /// <summary>
    /// Exposes the current map generation task for testing purposes.
    /// Tests can await this to wait for actual async completion instead of polling with timeouts.
    /// </summary>
    public Task? CurrentGenerationTask => _director?.CurrentGenerationTask;

    /// <summary>
    /// Gets the current generated map (available after map generation completes).
    /// Works with both regular grid and irregular mesh maps.
    /// </summary>
    public IGeneratedMap? CurrentGeneratedMap => _director?.CurrentGeneratedMap;

    /// <summary>
    /// Gets the current map data adapter for pathfinding and exploration.
    /// </summary>
    public IMapData? CurrentMapData => _director?.CurrentMapData;

    public void StartSession(
        List<CardSignature>? mapSeeds,
        List<CardSignature>? abilityCards,
        IMapGenerator mapGenerator,
        IVisibilityChecker? visibilityChecker = null)
    {
        ArgumentNullException.ThrowIfNull(mapGenerator);

        if (_director is not { } director)
        {
            ILog.Error($"{Name} was not injected, so it cannot start a session");
            return;
        }

        director.StartSession(mapSeeds, abilityCards, mapGenerator, visibilityChecker);
    }

    public void AdvanceSession() => _director?.AdvanceSession();

    public void ResetSession() => _director?.ResetSession();

    public void ReportStepShown() => _director?.ReportStepShown();

    public override void _Ready()
    {
        // Note: the world's RNG is seeded deterministically from the map seed cards during generation.
        // Do not call Randomize() here as it would make map generation non-reproducible

        if (!_injected)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        ILog.Print("GameSessionService ready and initialized");
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
            _director?.Close();
    }

    private void AdvanceSessionForGeneration(long generationId) => _director?.AdvanceForGeneration(generationId);

    private void ResetForNextSession() => _director?.ResetForNextSession();
}
