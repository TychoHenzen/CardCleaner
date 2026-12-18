using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// What one round of the mock combat did: the action it announces, the health afterwards, and, once a side is
/// out of health, who won and the message that ends the fight.
/// </summary>
internal sealed record CombatRound(
    string Action,
    int PlayerHealth,
    int PlayerMaxHealth,
    int EnemyHealth,
    int EnemyMaxHealth,
    bool? PlayerWon,
    string? EndMessage);

/// <summary>The mock combat the world map plays at a fight: two health pools and random hits.</summary>
internal interface IMockCombat
{
    /// <summary>Plays one round: one side hits the other, picked by the dice.</summary>
    CombatRound PlayRound(IRandom dice);
}

internal static class MockCombats
{
    internal const int PlayerMaxHealth = 50;
    internal const int EnemyMaxHealth = 30;

    internal static IMockCombat Create() => new MockCombat();

    private sealed class MockCombat : IMockCombat
    {
        private int _playerHealth = PlayerMaxHealth;
        private int _enemyHealth = EnemyMaxHealth;

        public CombatRound PlayRound(IRandom dice)
        {
            string action;
            if (dice.Randf() > 0.5f)
            {
                _enemyHealth -= dice.RandiRange(8, 15);
                action = "Player attacks!";
            }
            else
            {
                _playerHealth -= dice.RandiRange(5, 10);
                action = "Enemy attacks!";
            }

            var (playerWon, endMessage) = Outcome();
            return new CombatRound(
                action, _playerHealth, PlayerMaxHealth, _enemyHealth, EnemyMaxHealth, playerWon, endMessage);
        }

        private (bool? PlayerWon, string? EndMessage) Outcome()
        {
            if (_enemyHealth <= 0) return (true, "Victory!");
            if (_playerHealth <= 0) return (false, "Defeat!");
            return (null, null);
        }
    }
}
