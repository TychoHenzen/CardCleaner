using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

/// <summary>
/// Drives the session after its map exists: the state machine, the game timer,
/// exploration steps paced by the view, combat turns, loot, and cleanup.
/// It never touches a node: it asks for the game timer and for deferred calls through events, and the owner node
/// applies them.
/// </summary>
internal sealed class SessionFlow
{
    private const float ExplorationStepDelay = 0.1f;
    private const float CombatTurnDelay = 1.0f;

    private readonly ISessionWorld _world;
    private readonly IExplorationSession _exploration;
    private readonly ICombatSystemFactory _combatFactory;
    private SessionState _state = SessionState.WaitingForCards;
    private ICombatSystem? _combatSystem;
    // Moves the view has reported shown. Exploration waits while the session is ahead of the view.
    private int _shownMoves;
    private bool _waitingForView;

    internal event Action<SessionState>? StateChanged;
    internal event Action<List<CardSignature>>? LootGenerated;

    /// <summary>Raised with the seconds between two ticks of the game timer.</summary>
    internal event Action<float>? TimerWaitChanged;

    /// <summary>Raised when the game timer must run.</summary>
    internal event Action? TimerStartRequested;

    /// <summary>Raised when the game timer must stop.</summary>
    internal event Action? TimerStopRequested;

    /// <summary>Raised when the session must advance on the next idle frame.</summary>
    internal event Action? AdvanceRequested;

    /// <summary>Raised when the finished session must be reset on the next idle frame.</summary>
    internal event Action? ResetForNextSessionRequested;

    internal SessionFlow(
        ISessionWorld world,
        IExplorationSession exploration,
        ICombatSystemFactory combatFactory)
    {
        _world = world;
        _exploration = exploration;
        _combatFactory = combatFactory;
    }

    internal SessionState State
    {
        get => _state;
        set
        {
            if (_state == value)
                return;
            _state = value;
            StateChanged?.Invoke(value);
            ILog.Print($"Session state changed to: {value}");
        }
    }

    internal void StartExploration()
    {
        if (!_exploration.Start())
            return;

        TimerWaitChanged?.Invoke(ExplorationStepDelay);
        if (IsAheadOfView())
        {
            _waitingForView = true;
            return;
        }

        TimerStartRequested?.Invoke();
    }

    /// <summary>
    /// Records that the view has shown one more move. Once the view has shown every move, exploration takes its
    /// next step after the usual delay; the step is never taken inside this call.
    /// </summary>
    internal void ReportStepShown()
    {
        if (IsAheadOfView())
            _shownMoves++;

        if (!_waitingForView || IsAheadOfView())
            return;

        _waitingForView = false;
        if (State == SessionState.Exploring)
            TimerStartRequested?.Invoke();
    }

    private bool IsAheadOfView() => _shownMoves < _exploration.MoveCount;

    internal void StartCombat(List<CardSignature> abilityCards, CardSignature enemySeed)
    {
        ILog.Print($"Starting combat with {abilityCards.Count} ability cards...");

        _combatSystem = _combatFactory.Create(abilityCards, enemySeed, _world.Rng);
        _combatSystem.CombatEnded += OnCombatEnded;

        // Start combat timer
        TimerWaitChanged?.Invoke(CombatTurnDelay);
        TimerStartRequested?.Invoke();
    }

    internal void GenerateLoot(CardSignature baseSeed)
    {
        ILog.Print("Generating loot from defeated enemy...");

        var lootSignatures = LootGenerator.Generate(baseSeed, _world.Rng);

        CleanupCurrentSession();

        State = SessionState.SessionComplete;
        LootGenerated?.Invoke(lootSignatures);

        ILog.Print($"Session complete! Generated {lootSignatures.Count} loot cards");
        ResetForNextSessionRequested?.Invoke();
    }

    /// <summary>
    /// Stops the timer and drops the map, exploration, and combat of an abandoned session.
    /// </summary>
    internal void Reset()
    {
        CleanupCurrentSession();
    }

    /// <summary>One tick of the game timer.</summary>
    internal void OnTimerTimeout()
    {
        switch (State)
        {
            case SessionState.Exploring:
                ProcessExplorationStep();
                break;
            case SessionState.InCombat:
                ProcessCombatTurn();
                break;
        }
    }

    private void ProcessExplorationStep()
    {
        switch (_exploration.Step())
        {
            case ExplorationStepOutcome.EnemyFound:
                EnterState(SessionState.InCombat);
                break;
            case ExplorationStepOutcome.Completed:
                EnterState(SessionState.GeneratingLoot);
                break;
            default:
                WaitForViewIfAhead();
                break;
        }
    }

    /// <summary>
    /// Holds exploration after a step that moved the player until the view reports the move shown.
    /// </summary>
    private void WaitForViewIfAhead()
    {
        if (!IsAheadOfView())
            return;

        _waitingForView = true;
        TimerStopRequested?.Invoke();
    }

    /// <summary>
    /// Stops the game timer, switches state, and advances the session on the next idle frame.
    /// </summary>
    private void EnterState(SessionState state)
    {
        TimerStopRequested?.Invoke();
        State = state;
        AdvanceRequested?.Invoke();
    }

    private void ProcessCombatTurn()
    {
        if (_combatSystem == null) return;

        var shouldContinue = _combatSystem.ProcessTurn();

        if (!shouldContinue) TimerStopRequested?.Invoke();
    }

    private void OnCombatEnded()
    {
        if (_combatSystem?.PlayerWon != true)
        {
            ILog.Print("Combat lost! Session ending...");
            CleanupCurrentSession();
            State = SessionState.SessionComplete;
            ResetForNextSessionRequested?.Invoke();
            return;
        }

        _exploration.ResolveDefeatedEnemy();

        State = NextStateAfterVictory();
        AdvanceRequested?.Invoke();
    }

    private SessionState NextStateAfterVictory()
    {
        if (_world.EnemyCount > 0)
        {
            ILog.Print("Resuming exploration to find remaining enemies...");
            return SessionState.Exploring;
        }

        ILog.Print("All enemies destroyed! Generating loot...");
        return SessionState.GeneratingLoot;
    }

    private void CleanupCurrentSession()
    {
        TimerStopRequested?.Invoke();

        _world.ClearMap();

        _combatSystem = null;
        _exploration.Clear();
        _shownMoves = 0;
        _waitingForView = false;
    }
}
