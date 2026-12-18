using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

/// <summary>
/// The game timer of a session, a child of the <see cref="GameSessionService"/> node. It runs, stops and paces as
/// the session director asks, asks its owner for the deferred calls the director wants, and hands each tick back.
/// </summary>
internal sealed partial class SessionClock : Timer
{
    /// <summary>Follows the director's timer and deferred call requests and gives it each tick.</summary>
    internal void Follow(ISessionDirector director, GameSessionService owner)
    {
        director.TimerWaitChanged += seconds => WaitTime = seconds;
        director.TimerStartRequested += () => Start();
        director.TimerStopRequested += Stop;
        director.AdvanceRequested += () => owner.CallDeferred(GameSessionService.MethodName.AdvanceSession);
        director.GenerationAdvanceRequested += id =>
            owner.CallDeferred(GameSessionService.MethodName.AdvanceSessionForGeneration, id);
        director.ResetForNextSessionRequested += () =>
            owner.CallDeferred(GameSessionService.MethodName.ResetForNextSession);
        Timeout += director.OnTimerTimeout;
    }
}
