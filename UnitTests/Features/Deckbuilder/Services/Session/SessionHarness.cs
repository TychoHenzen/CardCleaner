using System;
using System.Collections.Generic;
using System.Threading;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// Stands in for the <see cref="GameSessionService"/> node around a session director: it runs the deferred calls and
/// the game timer that the node would, one frame at a time, so a test drives a whole session with no engine.
/// </summary>
internal sealed class SessionHarness
{
    private readonly Queue<Action> _deferred = new();

    /// <param name="reportsStepsShown">
    /// Whether the harness stands in for a view that reports every move shown at once. Without a report the session
    /// holds exploration after its first move.
    /// </param>
    internal SessionHarness(bool reportsStepsShown = true)
    {
        Director = SessionDirectors.Create(new SessionFactory(), new CombatSystemFactory(), HostProgress);
        Director.AdvanceRequested += () => _deferred.Enqueue(Director.AdvanceSession);
        Director.GenerationAdvanceRequested += id => _deferred.Enqueue(() => Director.AdvanceForGeneration(id));
        Director.ResetForNextSessionRequested += () => _deferred.Enqueue(Director.ResetForNextSession);
        Director.TimerStartRequested += () => TimerRunning = true;
        Director.TimerStopRequested += () => TimerRunning = false;
        Director.TimerWaitChanged += seconds => TimerWait = seconds;
        if (reportsStepsShown)
            Director.PlayerMovedWorld += _ => Director.ReportStepShown();
    }

    internal ISessionDirector Director { get; }

    internal bool TimerRunning { get; private set; }

    internal float TimerWait { get; private set; }

    /// <summary>The progress reporters hosted so far, and how many of them were released again.</summary>
    internal int ProgressHosted { get; private set; }

    internal int ProgressReleased { get; private set; }

    /// <summary>Runs every deferred call queued so far, and the ones those queue.</summary>
    internal void RunDeferred()
    {
        while (_deferred.Count > 0)
            _deferred.Dequeue().Invoke();
    }

    /// <summary>One frame: the deferred calls, then a tick of the game timer when it runs.</summary>
    internal void Step()
    {
        RunDeferred();
        if (!TimerRunning)
            return;

        Director.OnTimerTimeout();
        RunDeferred();
    }

    /// <summary>Steps until <paramref name="done"/> holds or <paramref name="maxSteps"/> frames passed.</summary>
    internal bool StepUntil(Func<bool> done, int maxSteps = 3000)
    {
        for (var step = 0; step < maxSteps && !done(); step++)
            Step();

        return done();
    }

    private ProgressHost HostProgress(Action<float> onProgress, CancellationToken cancellationToken)
    {
        ProgressHosted++;
        var host = ProgressHost.Immediate(onProgress, cancellationToken);
        return host with
        {
            Detach = () =>
            {
                ProgressReleased++;
                host.Detach();
            }
        };
    }
}
