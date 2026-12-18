using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Tests.TestUtilities.Fixtures;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.Session;

/// <summary>
/// The session director's initial state and what starting and advancing a session accepts: valid inputs begin map
/// generation, and null, empty or repeated starts change nothing.
/// </summary>
[TestSuite]
public class SessionDirectorStartTest
{
    private static readonly CardSignature Ability = new(new[] { 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f });

    private readonly SmallMapGenerator _generator = new();

    [TestCase]
    public void InitialStateIsWaitingForCards()
    {
        var harness = new SessionHarness();

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
    }

    [TestCase]
    public void StartingWithValidInputsBeginsGeneratingTheMap()
    {
        var harness = new SessionHarness();
        var changes = new List<SessionState>();
        harness.Director.StateChanged += changes.Add;
        var mapSeeds = new List<CardSignature> { new(new[] { 0.5f, -0.3f, 0.8f, 0f, 0f, 0f, 0f, 0f }) };
        var abilities = new List<CardSignature> { Ability, new(new[] { 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f }) };

        harness.Director.StartSession(mapSeeds, abilities, _generator, null);

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.GeneratingMap);
        AssertThat(changes).ContainsExactly(SessionState.GeneratingMap);
    }

    [TestCase]
    public void StartingWithNullMapSeedsChangesNothing()
    {
        var harness = new SessionHarness();
        var changes = 0;
        harness.Director.StateChanged += _ => changes++;

        harness.Director.StartSession(null, new List<CardSignature> { Ability }, _generator, null);

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void StartingWithoutAMapGeneratorThrowsAndChangesNothing()
    {
        var harness = new SessionHarness();
        var changes = 0;
        harness.Director.StateChanged += _ => changes++;
        var seeds = new List<CardSignature> { new(new[] { 0.5f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }) };
        Exception? caught = null;

        try
        {
            harness.Director.StartSession(seeds, new List<CardSignature> { Ability }, null!, null);
        }
        catch (ArgumentNullException ex)
        {
            caught = ex;
        }

        AssertThat(caught).IsNotNull();
        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void StartingWithEmptyMapSeedsChangesNothing()
    {
        var harness = new SessionHarness();

        harness.Director.StartSession(new List<CardSignature>(), new List<CardSignature> { Ability }, _generator, null);

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
    }

    [TestCase]
    public void StartingWithEmptyAbilityCardsChangesNothing()
    {
        var harness = new SessionHarness();
        var seeds = new List<CardSignature> { new(new[] { 0.5f, -0.3f, 0.8f, 0f, 0f, 0f, 0f, 0f }) };

        harness.Director.StartSession(seeds, new List<CardSignature>(), _generator, null);

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
    }

    [TestCase]
    public void StartingWhileASessionRunsChangesNothing()
    {
        var harness = new SessionHarness();
        var seeds = new List<CardSignature> { new() };
        var abilities = new List<CardSignature> { new() };
        harness.Director.StartSession(seeds, abilities, _generator, null);
        var changes = 0;
        harness.Director.StateChanged += _ => changes++;

        harness.Director.StartSession(seeds, abilities, _generator, null);

        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void AdvancingWhileWaitingForCardsChangesNothing()
    {
        var harness = new SessionHarness();
        var changes = 0;
        harness.Director.StateChanged += _ => changes++;

        harness.Director.AdvanceSession();

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public void ResettingAStartedSessionWaitsForCardsAgain()
    {
        var harness = new SessionHarness();
        harness.Director.StartSession(new List<CardSignature> { new() }, new List<CardSignature> { new() }, _generator,
            null);

        harness.Director.ResetSession();

        AssertThat(harness.Director.CurrentState).IsEqual(SessionState.WaitingForCards);
    }
}
