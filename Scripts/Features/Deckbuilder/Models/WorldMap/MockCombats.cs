using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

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

            var playerWon = PlayerWon();
            return new CombatRound(
                action, _playerHealth, PlayerMaxHealth, _enemyHealth, EnemyMaxHealth, playerWon, EndMessage(playerWon));
        }

        private bool? PlayerWon()
        {
            if (_enemyHealth <= 0) return true;
            return _playerHealth <= 0 ? false : null;
        }

        private static string? EndMessage(bool? playerWon) => playerWon switch
        {
            true => "Victory!",
            false => "Defeat!",
            _ => null
        };
    }
}
