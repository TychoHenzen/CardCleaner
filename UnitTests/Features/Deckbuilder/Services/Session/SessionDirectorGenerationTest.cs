using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Tests.TestUtilities.Fixtures;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// The session director's map generation: the first deferred call starts it, its map reaches the session, a finished
/// generation moves the session on to exploring, and progress reaches the listeners.
/// </summary>
[TestSuite]
public class SessionDirectorGenerationTest
{
    private static readonly CardSignature SeedCard = new(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f });

    private readonly SmallMapGenerator _generator = new();

    [TestCase]
    public void TheGenerationTaskExistsFromTheStartAndFinishesOnTheFirstDeferredCall()
    {
        var harness = new SessionHarness();

        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, _generator,
            null);
        var task = harness.Director.CurrentGenerationTask;
        AssertThat(task).IsNotNull();
        AssertBool(task!.IsCompleted).IsFalse();

        harness.RunDeferred();

        AssertBool(task.IsCompletedSuccessfully).IsTrue();
        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.Exploring);
    }

    [TestCase]
    public void StateChangesAreGeneratingTheMapThenExploring()
    {
        var harness = new SessionHarness();
        var history = new List<SessionState>();
        harness.Director.StateChanged += history.Add;

        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, _generator,
            null);
        harness.RunDeferred();

        AssertThat(history.Count).IsGreaterEqual(2);
        AssertThat(history[0]).IsEqual(SessionState.GeneratingMap);
        AssertThat(history[1]).IsEqual(SessionState.Exploring);
    }

    [TestCase]
    public void TheGeneratedMapIsPublishedToTheEventAndTheSession()
    {
        var harness = new SessionHarness();
        SimpleMapData? published = null;
        harness.Director.GeneratedMapReady += map => published = (SimpleMapData)((IGridGeneratedMap)map).RawMapData;

        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { new() },
            _generator, null);
        harness.RunDeferred();

        AssertThat(published).IsNotNull();
        AssertThat(published!.PassableTiles.Count).IsGreater(0);
        AssertThat(harness.Director.CurrentGeneratedMap).IsNotNull();
        AssertThat(harness.Director.CurrentMapData).IsNotNull();
    }

    [TestCase]
    public void SeveralMapSeedsGenerateAMap()
    {
        var harness = new SessionHarness();
        SimpleMapData? published = null;
        harness.Director.GeneratedMapReady += map => published = (SimpleMapData)((IGridGeneratedMap)map).RawMapData;
        var seeds = new List<CardSignature>
        {
            new(new[] { 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }),
            new(new[] { 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f }),
            new(new[] { 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f })
        };

        harness.Director.StartSession(seeds, new List<CardSignature> { new() }, _generator, null);
        harness.RunDeferred();

        AssertThat(published).IsNotNull();
        AssertThat(published!.PassableTiles.Count).IsGreater(0);
    }

    [TestCase]
    public void GenerationProgressReachesTheListenersAndTheReporterIsReleased()
    {
        var harness = new SessionHarness();
        var progress = new List<float>();
        harness.Director.ProgressUpdated += progress.Add;

        harness.Director.StartSession(new List<CardSignature> { SeedCard }, new List<CardSignature> { new() },
            _generator, null);
        harness.RunDeferred();

        AssertThat(progress).ContainsExactly(1f);
        AssertThat(harness.ProgressHosted).IsEqual(1);
        AssertThat(harness.ProgressReleased).IsEqual(1);
    }

    [TestCase]
    public void TheSameSeedCardsGenerateTheSameMapAfterAReset()
    {
        var harness = new SessionHarness();
        SimpleMapData? latest = null;
        harness.Director.GeneratedMapReady += map => latest = (SimpleMapData)((IGridGeneratedMap)map).RawMapData;
        var seeds = new List<CardSignature> { SeedCard };

        harness.Director.StartSession(seeds, new List<CardSignature> { new() }, _generator, null);
        harness.RunDeferred();
        var first = latest;
        harness.Director.ResetSession();
        harness.Director.StartSession(seeds, new List<CardSignature> { new() }, _generator, null);
        harness.RunDeferred();

        AssertThat(first).IsNotNull();
        AssertThat(latest).IsNotSame(first);
        AssertThat(latest!.PlayerStart).IsEqual(first!.PlayerStart);
        AssertThat(latest.EnemyPositions).ContainsExactly(first.EnemyPositions);
    }
}
