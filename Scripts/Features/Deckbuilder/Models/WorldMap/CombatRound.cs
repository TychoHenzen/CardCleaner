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
