using System;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>What the combat UI of the world map shows for the health of the two sides.</summary>
internal static class CombatHealthSheet
{
    /// <summary>The fill of a health bar, 0 to 100, for this health out of its maximum.</summary>
    internal static float BarValue(int health, int maxHealth) => (float)health / maxHealth * 100f;

    internal static string PlayerText(int health, int maxHealth) => $"Player: {Math.Max(0, health)}/{maxHealth}";

    internal static string EnemyText(int health, int maxHealth) => $"Enemy: {Math.Max(0, health)}/{maxHealth}";
}
