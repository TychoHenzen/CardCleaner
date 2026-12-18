using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Tests.TestUtilities.Fixtures;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// The view paces exploration: after a move the session waits for the view's report before its next step. A reset
/// cancels a generation that has not started or is in flight, and the stale one cannot touch the next session.
/// </summary>
[TestSuite]
public class SessionDirectorPacingResetTest
{
    private static readonly CardSignature SeedCard = new(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f });

    // Far more frames than the session needs for a step: without the hold, it would take several more moves.
    private const int HoldSteps = 100;

    [TestCase]
    public void ExplorationWaitsForTheViewToReportEachMoveShown()
    {
        var harness = new SessionHarness(false);
        var moves = 0;
        harness.Director.PlayerMovedWorld += _ => moves++;
        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { new() },
            new SmallMapGenerator(), null);

        harness.StepUntil(() => moves > 0, 300);
        AssertThat(moves).OverrideFailureMessage("The session never moved the player").IsEqual(1);

        for (var step = 0; step < HoldSteps; step++)
            harness.Step();
        AssertThat(moves).OverrideFailureMessage("The session stepped on without the view's report").IsEqual(1);
        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.Exploring);
        AssertBool(harness.TimerRunning).IsFalse();

        harness.Director.ReportStepShown();
        harness.StepUntil(() => moves > 1 || harness.Director.CurrentState != SessionState.Exploring, 300);
        AssertBool(moves > 1 || harness.Director.CurrentState != SessionState.Exploring)
            .OverrideFailureMessage("The session did not resume after the view's report")
            .IsTrue();
    }

    [TestCase]
    public void ResettingCancelsADeferredGenerationBeforeItStarts()
    {
        var harness = new SessionHarness();
        var generator = new CancellationBlockingMapGenerator();
        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, generator,
            null);
        var pending = harness.Director.CurrentGenerationTask;
        AssertThat(pending).IsNotNull();

        harness.Director.ResetSession();
        harness.RunDeferred();

        AssertBool(pending!.IsCanceled).IsTrue();
        AssertBool(generator.Started.Task.IsCompleted).IsFalse();
        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(harness.Director.CurrentGenerationTask).IsNull();
    }

    [TestCase]
    public async Task AStaleGenerationCannotOverrideTheNextSession()
    {
        var harness = new SessionHarness();
        var generator = new CancellationBlockingMapGenerator();
        var generatedMaps = 0;
        harness.Director.GeneratedMapReady += _ => generatedMaps++;
        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, generator,
            null);
        harness.RunDeferred();
        await generator.Started.Task;
        var stale = harness.Director.CurrentGenerationTask;
        AssertThat(stale).IsNotNull();

        harness.Director.ResetSession();
        await stale!;
        harness.RunDeferred();

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(harness.ProgressReleased).IsEqual(harness.ProgressHosted);

        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() },
            new SmallMapGenerator(), null);
        harness.RunDeferred();

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.Exploring);
        AssertThat(harness.Director.CurrentGeneratedMap).IsNotNull();
        AssertThat(generatedMaps).IsEqual(1);
        AssertThat(harness.ProgressReleased).IsEqual(harness.ProgressHosted);
    }

    [TestCase]
    public async Task ClosingTheDirectorCancelsTheGenerationInFlight()
    {
        var harness = new SessionHarness();
        var generator = new CancellationBlockingMapGenerator();
        var states = new List<SessionState>();
        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, generator,
            null);
        harness.RunDeferred();
        await generator.Started.Task;
        var inFlight = harness.Director.CurrentGenerationTask;
        harness.Director.StateChanged += states.Add;

        harness.Director.Close();
        await inFlight!;
        harness.RunDeferred();

        AssertThat(states.Count).IsEqual(0);
        AssertThat(harness.ProgressReleased).IsEqual(harness.ProgressHosted);
    }

    private sealed class CancellationBlockingMapGenerator : IMapGenerator
    {
        public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IGeneratedMap> GenerateAsync(
            MapGenerationConfig config,
            IProgress<float>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Started.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return null!;
        }
    }
}
