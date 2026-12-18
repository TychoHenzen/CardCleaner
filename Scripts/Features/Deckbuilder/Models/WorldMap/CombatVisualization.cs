using System;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Core.Randomness;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Plays a timer-driven <see cref="IMockCombat"/> on the combat UI and reports who won once one side runs out of
/// health.
/// </summary>
internal sealed class CombatVisualization
{
    private readonly Node _host;
    private readonly WorldMapCombatUI? _combatUI;
    private readonly Action<bool> _onFinished;
    private readonly IMockCombat _combat = MockCombats.Create();

    internal CombatVisualization(Node host, WorldMapCombatUI? combatUI, Action<bool> onFinished)
    {
        _host = host;
        _combatUI = combatUI;
        _onFinished = onFinished;
    }

    internal void Start()
    {
        var timer = new Timer();
        _host.AddChild(timer);
        timer.WaitTime = 1.0f;
        timer.Timeout += () => PlayRound(timer);
        timer.Start();
    }

    private void PlayRound(Timer timer)
    {
        var dice = RandomSources.Create();
        dice.Randomize();

        var round = _combat.PlayRound(dice);
        _combatUI?.UpdateAction(round.Action);
        _combatUI?.UpdateHealth(round.PlayerHealth, round.PlayerMaxHealth, round.EnemyHealth, round.EnemyMaxHealth);

        if (round.PlayerWon is not { } playerWon) return;

        _combatUI?.UpdateAction(round.EndMessage!);
        timer.QueueFree();
        _onFinished(playerWon);
    }
}
